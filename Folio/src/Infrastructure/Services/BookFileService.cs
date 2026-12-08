// src/Infrastructure/Services/BookFileService.cs

using System.IO;
using System.IO.Compression;
using System.Text;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Core.IO;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <inheritdoc cref="IBookFileService"/>
internal sealed class BookFileService(
    ILogger<BookFileService> logger,
    IEncodingDetector encodingDetector) : IBookFileService {
    private const int BufferSize = 81920;

    /// <inheritdoc/>
    /// <inheritdoc/>
    public Task DeleteArchiveAsync(string filePath, CancellationToken ct = default) {
        // The container is the zip for archived books and the file itself for plain ones.
        var containerPath = ArchiveEntryPath.Parse(filePath).ArchivePath;

        try {
            if (File.Exists(containerPath))
                File.Delete(containerPath);
            else
                logger.LogWarning("Book file not found on disk, skipping: '{Path}'", containerPath);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Filesystem failures must not block the already-committed database change.
            logger.LogError(ex, "Failed to delete book file '{Path}'", containerPath);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task<string> StoreAsArchiveAsync(
        string sourceStoredPath, string targetFolder, string fileName, CancellationToken ct = default) {
        if (string.IsNullOrWhiteSpace(fileName)
            || !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            throw new ArgumentException("File name must be a non-empty name without folders.", nameof(fileName));

        Directory.CreateDirectory(targetFolder);
        var archivePath = Path.Combine(targetFolder, fileName + ".zip");
        var source = ArchiveEntryPath.Parse(sourceStoredPath);

        // Write under a unique temp name and rename at the end: a crash or cancellation
        // never leaves a half-written archive under the real name.
        var tempPath = Path.Combine(targetFolder, $"{Guid.NewGuid():N}.tmp");
        try {
            await WriteSingleEntryArchiveAsync(tempPath, fileName, source, ct);
            File.Move(tempPath, archivePath, overwrite: false); // IOException if the name is taken
        } catch {
            TryDelete(tempPath);
            throw;
        }

        return new ArchiveEntryPath(archivePath, fileName).ToString();
    }

    private async Task WriteSingleEntryArchiveAsync(
        string archivePath, string entryName, ArchiveEntryPath source, CancellationToken ct) {
        await using var archiveStream = new FileStream(
            archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: false, Encoding.UTF8);

        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        await CopySourceAsync(source, entryStream, ct);
    }

    /// <inheritdoc/>
    public Task<string> MoveToFolderAsync(string storedPath, string targetFolder, CancellationToken ct = default) {
        ct.ThrowIfCancellationRequested();

        var current = ArchiveEntryPath.Parse(storedPath);
        var destination = Path.Combine(targetFolder, Path.GetFileName(current.ArchivePath));

        // Already in the target folder — nothing to move.
        if (string.Equals(Path.GetFullPath(destination), Path.GetFullPath(current.ArchivePath),
                StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(storedPath);

        Directory.CreateDirectory(targetFolder);
        File.Move(current.ArchivePath, destination, overwrite: false);

        var newStoredPath = current.IsArchived
            ? new ArchiveEntryPath(destination, current.EntryName!).ToString()
            : destination;

        return Task.FromResult(newStoredPath);
    }

    public Task DeleteEmptyParentFoldersAsync(string folder, string stopFolder, CancellationToken ct = default) {
        try {
            var current = Path.GetFullPath(folder);

            while (IsStrictlyInside(current, stopFolder)
                   && Directory.Exists(current)
                   && !Directory.EnumerateFileSystemEntries(current).Any()) {
                ct.ThrowIfCancellationRequested();

                Directory.Delete(current);
                current = Path.GetDirectoryName(current)!; // inside stopFolder, so a parent always exists
            }
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Leftover empty folders are harmless — never fail the caller because of them.
            logger.LogWarning(ex, "Failed to clean up empty folders above '{Folder}'", folder);
        }

        return Task.CompletedTask;
    }

    // Mutual containment means the same folder, so "strictly inside" is one-way containment.
    private static bool IsStrictlyInside(string child, string parent) =>
        FolderPaths.IsInside(child, parent) && !FolderPaths.IsInside(parent, child);

    /// <inheritdoc/>
    public Task DeleteEmptyFolderTreeAsync(string folder, CancellationToken ct = default) {
        try {
            DeleteIfEmpty(folder, ct);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Leftover empty folders are harmless — never fail the caller because of them.
            logger.LogWarning(ex, "Failed to clean up empty folders under '{Folder}'", folder);
        }

        return Task.CompletedTask;
    }

    private static void DeleteIfEmpty(string folder, CancellationToken ct) {
        if (!Directory.Exists(folder)) return;

        foreach (var subFolder in Directory.EnumerateDirectories(folder)) {
            ct.ThrowIfCancellationRequested();
            DeleteIfEmpty(subFolder, ct);
        }

        // Directory.Delete without "recursive" throws on a non-empty folder — a second safety net.
        if (!Directory.EnumerateFileSystemEntries(folder).Any())
            Directory.Delete(folder);
    }

    /// <summary>Streams the source book — a plain file or an archive entry — into <paramref name="destination"/>.</summary>
    private async Task CopySourceAsync(ArchiveEntryPath source, Stream destination, CancellationToken ct) {
        await using var fileStream = new FileStream(
            source.ArchivePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);

        if (!source.IsArchived) {
            await fileStream.CopyToAsync(destination, ct);
            return;
        }

        // Entry names in older archives may not be UTF-8, so the archive's encoding is detected first.
        var nameEncoding = encodingDetector.DetectFile(source.ArchivePath);
        using var zip = new ZipArchive(fileStream, ZipArchiveMode.Read, leaveOpen: true, nameEncoding);

        var entry = zip.GetEntry(source.EntryName!)
                    ?? throw new FileNotFoundException($"Entry '{source.EntryName}' not found in '{source.ArchivePath}'.");

        await using var entryContent = entry.Open();
        await entryContent.CopyToAsync(destination, ct);
    }

    private void TryDelete(string path) {
        try {
            File.Delete(path);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            logger.LogWarning(ex, "Failed to delete temporary file '{Path}'", path);
        }
    }
}
