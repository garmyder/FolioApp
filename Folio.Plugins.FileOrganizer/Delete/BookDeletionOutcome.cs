// Folio.Plugins.FileOrganizer/Delete/BookDeletionOutcome.cs

using Folio.Contracts.DTOs;
using Folio.Plugins.FileOrganizer.Apply;

namespace Folio.Plugins.FileOrganizer.Delete;

/// <summary>
/// The outcome of deleting one book: which book it was, whether it succeeded,
/// and the error message when it didn't.
/// </summary>
public sealed record BookDeletionOutcome {
    public required BookDto Book { get; init; }
    public required ApplyOutcomeStatus Status { get; init; }
    public string? ErrorMessage { get; init; }
}
