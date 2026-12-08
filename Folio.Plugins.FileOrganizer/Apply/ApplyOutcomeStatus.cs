// Folio.Plugins.FileOrganizer/Apply/ApplyOutcomeStatus.cs

namespace Folio.Plugins.FileOrganizer.Apply;

/// <summary>
/// The per-entry result of an Apply run, shown as a status icon in the UI.
/// </summary>
public enum ApplyOutcomeStatus {
    Skipped,
    Success,
    Failed
}
