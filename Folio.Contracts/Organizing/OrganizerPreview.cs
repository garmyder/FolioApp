// Folio.Contracts/Organizing/OrganizerPreview.cs

namespace Folio.Contracts.Organizing;

/// <summary>One object chosen in the plugin: a single file or a whole folder, with the books it stands for.</summary>
/// <param name="IsFolder">True for a folder (only the folder path is renamed), false for a file (only the file name).</param>
/// <param name="Name">Display name of the object; used as the "before" name of a folder.</param>
/// <param name="RelativePath">Folder path relative to the library root (folders only).</param>
/// <param name="BookIds">The book of a file selection (exactly one), or every book beneath a folder.</param>
public sealed record OrganizerPreviewSelection(bool IsFolder, string Name, string RelativePath, IReadOnlyList<long> BookIds);

/// <summary>The simulated outcome for one selection. <paramref name="SelectionIndex"/> points into the request list.</summary>
public sealed record OrganizerPreviewGroup(
    int SelectionIndex,
    string BeforeName,
    string? AfterName,
    string? AfterNameFallbackReason,
    IReadOnlyList<OrganizerPreviewEntry> Entries);

/// <summary>The simulated outcome for one book. <paramref name="TargetPath"/> is null for Skipped and Error.</summary>
public sealed record OrganizerPreviewEntry(
    long BookId,
    string CurrentPath,
    string? TargetPath,
    RenamingPreviewStatus Status,
    string? ErrorMessage);
