// src/Application/Organizing/LibraryLayout.cs

using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Core.Settings;

namespace Folio.Application.Organizing;

/// <summary>Where the current library keeps its book files, and how stored book paths map to logical ones.</summary>
internal sealed class LibraryLayout(AppSettings settings, ICurrentLibraryContext currentLibrary) {
    /// <summary>Root folder of the current library.</summary>
    /// <exception cref="InvalidOperationException">No folder is configured for the library.</exception>
    public string RootFolder =>
        settings.ImportFolderByLibrary.TryGetValue(currentLibrary.DbFilePath!, out var root) && !string.IsNullOrWhiteSpace(root)
            ? root
            : throw new InvalidOperationException(
                $"No import folder configured for library '{currentLibrary.DbFilePath}'.");

    /// <summary>
    /// Logical path of a stored book path, relative to <see cref="RootFolder"/>: the folder plus the book's
    /// own file name — the archive entry for archived books, never the physical ".zip" wrapper.
    /// </summary>
    public string GetLogicalPath(string storedPath) {
        var root = RootFolder;
        var current = ArchiveEntryPath.Parse(storedPath);

        var folder = Path.GetDirectoryName(current.ArchivePath) ?? string.Empty;
        var fileName = Path.GetFileName(current.IsArchived ? current.EntryName! : current.ArchivePath);

        // A book in the library root has no folder part (GetRelativePath yields "." for it).
        var relativeFolder = Path.GetRelativePath(root, folder);
        return Path.Combine(relativeFolder == "." ? string.Empty : relativeFolder, fileName);
    }
}
