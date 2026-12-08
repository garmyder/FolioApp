// Folio.Plugins.FileOrganizer/Delete/IBookDeletionService.cs

using Folio.Contracts.DTOs;

namespace Folio.Plugins.FileOrganizer.Delete;

/// <summary>
/// Deletes books (the physical file and the library record) through the host.
/// </summary>
public interface IBookDeletionService {
    /// <summary>
    /// Deletes every given book, one by one. A failure on one book never stops the rest;
    /// it is reported in that book's outcome instead.
    /// </summary>
    Task<IReadOnlyList<BookDeletionOutcome>> DeleteAsync(IReadOnlyList<BookDto> books, CancellationToken ct = default);
}
