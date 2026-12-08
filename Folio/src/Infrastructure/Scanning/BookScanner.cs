// src/Infrastructure/Scanning/BookScanner.cs

using System.IO;
using System.Threading.Channels;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Formats.Abstractions;

namespace Folio.Infrastructure.Scanning;

internal sealed class BookScanner(
    IEnumerable<IMetadataParser> parsers,
    IEnumerable<IArchiveScanner> archiveScanners,
    IFormatRegistry registry,
    IFileHasher hasher) : IBookScanner {
    private static readonly HashSet<string> ArchiveExtensions =
        new([".zip"], StringComparer.OrdinalIgnoreCase);

    // Work is a mix of I/O (disk read) and CPU (hash + parsing) — core count is a reasonable default.
    private static readonly int DegreeOfParallelism = Environment.ProcessorCount;

    /// <inheritdoc />
    public IAsyncEnumerable<ScannedFile> ScanAsync(
        string directoryPath, ScanOptions options, CancellationToken ct = default) {
        // Bounded channel: parallel producers write results as they finish; the single
        // consumer (ImportService) still reads a plain sequential stream — public
        // contract (IAsyncEnumerable<ScannedFile>) is unchanged.
        var channel = Channel.CreateBounded<ScannedFile>(new BoundedChannelOptions(DegreeOfParallelism * 2) {
            SingleReader = true,
            SingleWriter = false
        });

        _ = RunScanAsync(directoryPath, options, channel.Writer, ct);

        return channel.Reader.ReadAllAsync(ct);
    }

    private async Task RunScanAsync(
        string directoryPath, ScanOptions options, ChannelWriter<ScannedFile> writer, CancellationToken ct) {
        Exception? error = null;
        try {
            var searchOption = options.Recursive
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            await Parallel.ForEachAsync(
                EnumerateWorkItems(directoryPath, searchOption),
                new ParallelOptions { MaxDegreeOfParallelism = DegreeOfParallelism, CancellationToken = ct },
                async (workItem, itemCt) => {
                    foreach (var scanned in await workItem(itemCt))
                        await writer.WriteAsync(scanned, itemCt);
                });
        } catch (Exception ex) {
            error = ex;
        } finally {
            // Completing with the exception (if any) surfaces it to the consumer's enumeration.
            writer.Complete(error);
        }
    }

    /// <summary>
    /// One work unit per direct file or per archive — an archive's own entries are parsed
    /// sequentially within its unit, but different units (files/archives) run in parallel.
    /// </summary>
    private IEnumerable<Func<CancellationToken, Task<IReadOnlyList<ScannedFile>>>> EnumerateWorkItems(
        string directoryPath, SearchOption searchOption) {
        foreach (var filePath in Directory.EnumerateFiles(directoryPath, "*.*", searchOption)) {
            var ext = Path.GetExtension(filePath);

            if (registry.Match(filePath) is not null) {
                yield return async itemCt => [await ScanFileAsync(filePath, itemCt)];
                continue;
            }

            if (!ArchiveExtensions.Contains(ext)) continue;

            var scanner = archiveScanners.FirstOrDefault(s => s.CanHandle(filePath));
            if (scanner is null) continue;

            yield return itemCt => ScanArchiveAsync(filePath, scanner, itemCt);
        }
    }

    /// <inheritdoc />
    public async Task<int> CountAsync(
        string directoryPath,
        ScanOptions options,
        IProgress<int>? progress = null,
        CancellationToken ct = default) {
        var searchOption = options.Recursive
            ? SearchOption.AllDirectories
            : SearchOption.TopDirectoryOnly;

        var allFiles = Directory.EnumerateFiles(directoryPath, "*.*", searchOption).ToList();

        // Direct book files: just an extension check — free, no I/O.
        var total = allFiles.Count(f => registry.Match(f) is not null);
        progress?.Report(total);

        // Archives require actually opening the file to count entries — the only
        // I/O-bound part of counting, so the only part worth parallelizing.
        var archivePaths = allFiles.Where(f => ArchiveExtensions.Contains(Path.GetExtension(f))).ToList();
        if (archivePaths.Count == 0) return total;

        await Parallel.ForEachAsync(
            archivePaths,
            new ParallelOptions { MaxDegreeOfParallelism = DegreeOfParallelism, CancellationToken = ct },
            async (archivePath, itemCt) => {
                var scanner = archiveScanners.FirstOrDefault(s => s.CanHandle(archivePath));
                if (scanner is null) return;

                var count = await scanner.CountEntriesAsync(archivePath, itemCt);
                progress?.Report(Interlocked.Add(ref total, count));
            });

        return total;
    }

    /// <inheritdoc />
    public async Task<BookMetadata> ParseFileAsync(string filePath, CancellationToken ct = default) {
        await using var resolved = await ResolveFileAsync(filePath, ct);

        var parser = FindParser(resolved.Path)
                     ?? throw new NotSupportedException($"No parser for '{Path.GetExtension(resolved.Path)}'.");

        var buffer = await File.ReadAllBytesAsync(resolved.Path, ct);
        await using var content = new MemoryStream(buffer, writable: false);
        return await parser.ParseAsync(resolved.Path, content, ct);
    }

    /// <inheritdoc />
    public async Task<ResolvedBookFile> ResolveFileAsync(string filePath, CancellationToken ct = default) {
        var sep = filePath.IndexOf("::", StringComparison.Ordinal);
        if (sep < 0)
            return new ResolvedBookFile(filePath, isTemporary: false);

        var archivePath = filePath[..sep];
        var entryName = filePath[(sep + 2)..];

        var archiveScanner = archiveScanners.FirstOrDefault(s => s.CanHandle(archivePath))
                             ?? throw new NotSupportedException($"No archive scanner for '{archivePath}'.");

        await foreach (var archived in archiveScanner.ExtractBooksAsync(archivePath, ct)) {
            if (archived.OriginalName != entryName) {
                await archived.Content.DisposeAsync();
                continue;
            }

            await using (archived.Content) {
                var ext = Path.GetExtension(entryName);
                var tempPath = await ExtractToTempFileAsync(archived.Content, ext, ct);
                return new ResolvedBookFile(tempPath, isTemporary: true);
            }
        }

        throw new FileNotFoundException($"Entry '{entryName}' not found in archive '{archivePath}'.");
    }

    private static async Task<string> ExtractToTempFileAsync(Stream content, string extension, CancellationToken ct) {
        var tempPath = Path.ChangeExtension(Path.GetTempFileName(), extension);
        await using var fs = File.Create(tempPath);
        await content.CopyToAsync(fs, ct);
        return tempPath;
    }

    // ── Direct file ───────────────────────────────────────────────────────

    private async Task<ScannedFile> ScanFileAsync(string filePath, CancellationToken ct) {
        try {
            var parser = FindParser(filePath)
                         ?? throw new NotSupportedException($"No parser for '{Path.GetExtension(filePath)}'.");

            // Single disk read — the same buffer feeds both the hash and the parser
            // (previously: one open for hashing, another for parsing).
            var buffer = await File.ReadAllBytesAsync(filePath, ct);
            var hash = hasher.ComputeHash(buffer);

            await using var content = new MemoryStream(buffer, writable: false);
            var metadata = await parser.ParseAsync(filePath, content, ct);

            return new ScannedFile(filePath, hash, buffer.LongLength, metadata, Error: null);
        } catch (Exception ex) {
            return ErrorFile(filePath, ex.Message);
        }
    }

    // ── Archive ───────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<ScannedFile>> ScanArchiveAsync(
        string archivePath, IArchiveScanner scanner, CancellationToken ct) {
        var results = new List<ScannedFile>();

        await foreach (var archived in scanner.ExtractBooksAsync(archivePath, ct))
            await using (archived.Content)
                results.Add(await ScanArchivedBookAsync(archivePath, archived, ct));

        return results;
    }

    private async Task<ScannedFile> ScanArchivedBookAsync(
        string archivePath, ArchivedBook archived, CancellationToken ct) {
        var ext = Path.GetExtension(archived.OriginalName);
        var virtualPath = BuildVirtualPath(archivePath, archived.OriginalName);
        var parser = FindParser(ext);

        if (parser is null)
            return ErrorFile(virtualPath, $"No parser for '{ext}' inside archive.");

        try {
            // ZipArchiveScanner already buffers the entry fully in memory — no temp file
            // needed now that parsers read from a Stream directly (was: extract → 2 reads).
            var buffer = archived.Content is MemoryStream ms
                ? ms.ToArray()
                : await ReadAllBytesAsync(archived.Content, ct);

            var hash = hasher.ComputeHash(buffer);

            await using var content = new MemoryStream(buffer, writable: false);
            var metadata = await parser.ParseAsync(virtualPath, content, ct);

            return new ScannedFile(virtualPath, hash, archived.SizeBytes, metadata, Error: null);
        } catch (Exception ex) {
            return ErrorFile(virtualPath, ex.Message);
        }
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream, CancellationToken ct) {
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        return ms.ToArray();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private IMetadataParser? FindParser(string filePathOrExt) {
        var ext = filePathOrExt.StartsWith('.') ? filePathOrExt : Path.GetExtension(filePathOrExt);
        return parsers.FirstOrDefault(p => p.CanParse(ext));
    }

    private static string BuildVirtualPath(string archivePath, string entryName) =>
        $"{archivePath}::{entryName}";

    private static ScannedFile ErrorFile(string path, string error) =>
        new(path, string.Empty, 0, Metadata: null, error);
}
