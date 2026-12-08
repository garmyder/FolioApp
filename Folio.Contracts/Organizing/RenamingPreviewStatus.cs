// Folio.Contracts/Organizing/RenamingPreviewStatus.cs

namespace Folio.Contracts.Organizing;

/// <summary>Outcome of simulating the renaming rules against a single book.</summary>
public enum RenamingPreviewStatus {
    NoChange,
    WillApply,
    WillOverwrite,
    Skipped,
    Error
}
