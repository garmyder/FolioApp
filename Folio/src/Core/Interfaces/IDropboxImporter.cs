// src/Core/Interfaces/IDropboxImporter.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Performs one dropbox pass: imports every new book found in the dropbox folder into the
/// current library and moves its file into the library folder.
/// </summary>
public interface IDropboxImporter {
    /// <summary>
    /// Files that cannot be imported (parse errors, name collisions, multi-book archives)
    /// stay in the dropbox and are counted in <see cref="IImportReport.Failed"/>; duplicates
    /// stay too and are counted in <see cref="IImportReport.Skipped"/>.
    /// Throws if the database save fails (the failing file is put back first).
    /// </summary>
    /// <param name="dropboxFolder">Folder to take new books from (scanned recursively).</param>
    /// <param name="libraryFolder">Root folder of the current library; placements are relative to it.</param>
    Task<IImportReport> ImportAsync(
        string dropboxFolder,
        string libraryFolder,
        IProgress<DropboxProgress>? progress = null,
        CancellationToken ct = default);
}

/// <summary>Progress of a dropbox pass: files handled so far out of the total found.</summary>
public readonly record struct DropboxProgress(int Processed, int Total, string? Title);
