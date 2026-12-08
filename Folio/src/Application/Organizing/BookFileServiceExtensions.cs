// src/Application/Organizing/BookFileServiceExtensions.cs

using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;

namespace Folio.Application.Organizing;

internal static class BookFileServiceExtensions {
    /// <summary>
    /// Removes the folders that held the given book files once those files are gone, then each empty
    /// parent in turn, stopping at the first folder with content. The library root is never removed,
    /// and folders that still hold other books (including co-authored ones filed under their first
    /// author) are left untouched. Best-effort, like <see cref="IBookFileService.DeleteEmptyParentFoldersAsync"/>.
    /// </summary>
    public static async Task PruneEmptyParentFoldersAsync(
        this IBookFileService fileService, IEnumerable<string> storedPaths, string rootFolder, CancellationToken ct = default) {
        var folders = storedPaths
            .Select(path => Path.GetDirectoryName(ArchiveEntryPath.Parse(path).ArchivePath))
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var folder in folders)
            await fileService.DeleteEmptyParentFoldersAsync(folder, rootFolder, ct);
    }
}
