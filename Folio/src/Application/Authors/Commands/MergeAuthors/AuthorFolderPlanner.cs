// src/Application/Authors/Commands/MergeAuthors/AuthorFolderPlanner.cs

using System.IO;
using Folio.Core.Domain;

namespace Folio.Application.Authors.Commands.MergeAuthors;

/// <summary>Pure path calculations for relocating an author's books after a merge.</summary>
internal static class AuthorFolderPlanner {
    /// <summary>
    /// Returns the deepest folder that contains all given books ("the author's folder"),
    /// or <c>null</c> when there is none (no books, or paths share nothing but a drive root).
    /// </summary>
    public static string? CommonFolder(IEnumerable<string> storedPaths) {
        string[]? common = null;

        foreach (var stored in storedPaths) {
            var folder = Path.GetDirectoryName(ArchiveEntryPath.Parse(stored).ArchivePath);
            if (string.IsNullOrEmpty(folder)) return null;

            var parts = folder.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            common = common is null
                ? parts
                : common.Zip(parts)
                    .TakeWhile(p => string.Equals(p.First, p.Second, StringComparison.OrdinalIgnoreCase))
                    .Select(p => p.First)
                    .ToArray();
        }

        // Length 1 is a bare drive ("D:") or root — never treat that as an author's folder.
        return common is { Length: > 1 } ? string.Join(Path.DirectorySeparatorChar, common) : null;
    }

    /// <summary>
    /// Maps a source book's folder into the target author's folder, keeping the sub-path
    /// relative to the source author's folder (e.g. a series folder).
    /// </summary>
    public static string ResolveTargetFolder(string sourceRoot, string targetRoot, string storedPath) {
        var bookFolder = Path.GetDirectoryName(ArchiveEntryPath.Parse(storedPath).ArchivePath)!;
        return Path.GetFullPath(Path.Combine(targetRoot, Path.GetRelativePath(sourceRoot, bookFolder)));
    }
}
