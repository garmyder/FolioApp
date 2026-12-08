// Folio.Plugins.FileOrganizer/Apply/RenamingApplyOutcome.cs

using Folio.Plugins.FileOrganizer.Preview;

namespace Folio.Plugins.FileOrganizer.Apply;

/// <summary>
/// The outcome of applying one previewed entry: which entry it was, whether it succeeded,
/// and the error message when it didn't.
/// </summary>
public sealed record RenamingApplyOutcome {
    public required RenamingPreviewEntry Entry { get; init; }
    public required ApplyOutcomeStatus Status { get; init; }
    public string? ErrorMessage { get; init; }
}
