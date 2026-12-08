// Folio.Plugins.FileOrganizer/Preview/RenamingPreviewEntry.cs

using Folio.Contracts.DTOs;
using Folio.Contracts.Organizing;

namespace Folio.Plugins.FileOrganizer.Preview;

/// <summary>
/// The simulated outcome of applying a rule set to a single book: the current path,
/// the resolved target path (already collision-adjusted), and its final status.
/// </summary>
public sealed record RenamingPreviewEntry {
    public required BookDto Book { get; init; }
    public required string CurrentPath { get; init; }

    /// <summary>
    /// The path that will be used verbatim on Apply. Null when Status is Skipped or Error.
    /// </summary>
    public string? TargetPath { get; init; }

    public required RenamingPreviewStatus Status { get; init; }
    public string? ErrorMessage { get; init; }
}
