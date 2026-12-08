// src/Core/Interfaces/IBookScanner.cs

using System.IO;
using Folio.Core.Domain;

namespace Folio.Core.Interfaces;

public interface IBookScanner {
    IAsyncEnumerable<ScannedFile> ScanAsync(
        string directoryPath, ScanOptions options, CancellationToken ct = default);

    Task<int> CountAsync(
        string directoryPath, ScanOptions options,
        IProgress<int>? progress = null, CancellationToken ct = default);

    Task<BookMetadata> ParseFileAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// Resolves a plain or virtual ("archivePath::entryName") file path to a real,
    /// on-disk file path suitable for direct file APIs (e.g. XmlReader).
    /// For plain paths, returns a handle wrapping the original path (no copy, no cleanup
    /// on dispose). For archive-embedded entries, extracts the entry to a temporary file;
    /// disposing the returned handle deletes it.
    /// </summary>
    Task<ResolvedBookFile> ResolveFileAsync(string filePath, CancellationToken ct = default);
}

/// <summary>A resolved, real on-disk path for a book source file, with cleanup semantics.</summary>
public sealed class ResolvedBookFile(string path, bool isTemporary) : IAsyncDisposable {
    public string Path { get; } = path;

    public ValueTask DisposeAsync() {
        if (isTemporary && File.Exists(Path))
            File.Delete(Path);
        return ValueTask.CompletedTask;
    }
}
