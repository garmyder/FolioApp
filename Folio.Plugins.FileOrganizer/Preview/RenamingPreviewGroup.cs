// Folio.Plugins.FileOrganizer/Preview/RenamingPreviewGroup.cs

using Folio.Plugins.FileOrganizer.Picker;

namespace Folio.Plugins.FileOrganizer.Preview;

/// <summary>
/// The simulated outcome for one object the user selected — a single file or a whole folder.
/// A file selection always yields exactly one entry; a folder selection yields one entry per
/// book found beneath it, and AfterName is null when those entries disagree on the renamed
/// segment (only possible when a rule chain restructures the path differently per book).
/// </summary>
public sealed record RenamingPreviewGroup {
    public required PickerNode SelectedNode { get; init; }
    public required string BeforeName { get; init; }
    public string? AfterName { get; init; }
    public required IReadOnlyList<RenamingPreviewEntry> Entries { get; init; }
    public string? AfterNameFallbackReason { get; init; }
}
