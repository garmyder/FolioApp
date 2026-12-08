// src/Application/Organizing/RenamingPlan.cs

using Folio.Contracts.Organizing;

namespace Folio.Application.Organizing;

/// <summary>Which parts of a book's path the rules may change.</summary>
internal enum PlanScope {
    /// <summary>Only the file name; the folder is kept (a file was selected).</summary>
    FileName,

    /// <summary>Only the folder path; the file name is kept (a folder was selected).</summary>
    FolderPath,

    /// <summary>
    /// Both, for a book that is not in the library yet (import): the book has no current location,
    /// so an unchanged result is still checked for collisions.
    /// </summary>
    Place
}

/// <summary>
/// The planned outcome for one book: its current path, the resolved (collision-adjusted)
/// target path and the status. <paramref name="TargetPath"/> is null for Skipped and Error.
/// </summary>
internal sealed record PlanEntry(
    string CurrentPath,
    string? TargetPath,
    RenamingPreviewStatus Status,
    string? ErrorMessage = null);
