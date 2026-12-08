// src/Infrastructure/Scanning/Writers/BookFileWriter.cs

using System.IO;
using System.IO.Compression;
using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Scanning.Writers;

/// <summary>
/// Writes updated file content back to disk for a single book, atomically.
/// Handles both plain filesystem paths and virtual "archivePath::entryName"
/// paths pointing at an entry inside a zip archive (see BookScanner.BuildVirtualPath).
/// </summary>
internal sealed class BookFileWriter(IEncodingDetector encodingDetector) {
    public async Task WriteAsync(string filePath, byte[] content, CancellationToken ct = default) {
        var sep = filePath.IndexOf("::", StringComparison.Ordinal);

        if (sep < 0) {
            await WritePlainFileAsync(filePath, content, ct);
            return;
        }

        var archivePath = filePath[..sep];
        var entryName = filePath[(sep + 2)..];
        await WriteZipEntryAsync(archivePath, entryName, content, ct);
    }

    private static async Task WritePlainFileAsync(string path, byte[] content, CancellationToken ct) {
        var tempPath = path + ".tmp";
        await File.WriteAllBytesAsync(tempPath, content, ct);
        File.Move(tempPath, path, overwrite: true);
    }

    private async Task WriteZipEntryAsync(
        string archivePath, string entryName, byte[] content, CancellationToken ct) {
        var nameEncoding = encodingDetector.DetectFile(archivePath);
        var tempArchivePath = archivePath + ".tmp";
        File.Copy(archivePath, tempArchivePath, overwrite: true);

        try {
            await using (var fs = new FileStream(tempArchivePath, FileMode.Open, FileAccess.ReadWrite))
            await using (var zip = new ZipArchive(fs, ZipArchiveMode.Update, leaveOpen: false, nameEncoding)) {
                var entry = zip.GetEntry(entryName)
                            ?? throw new InvalidOperationException(
                                $"Entry '{entryName}' not found in archive '{archivePath}'.");
                entry.Delete();

                var newEntry = zip.CreateEntry(entryName);
                await using var entryStream = await newEntry.OpenAsync(ct);
                await entryStream.WriteAsync(content, ct);
            }

            File.Move(tempArchivePath, archivePath, overwrite: true);
        } catch {
            File.Delete(tempArchivePath);
            throw;
        }
    }
}
