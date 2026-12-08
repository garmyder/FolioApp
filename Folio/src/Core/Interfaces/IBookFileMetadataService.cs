// Folio.Core/Interfaces/IBookFileMetadataService.cs

using Folio.Contracts.DTOs;

namespace Folio.Core.Interfaces;

/// <summary>
/// Reads and rewrites a book's physical-file title metadata (e.g. FB2 title-info)
/// and resyncs the Book entity afterward. Shared by the plugin metadata-editor facade
/// (<c>BookMetadataApi</c>) and internal Application-layer flows (e.g. author merge)
/// that need to keep the physical file in sync with a DB-side identity change.
/// Throws on failure — callers decide whether that's fatal (plugin facade wraps it
/// into <c>OperationResult</c>) or best-effort (merge handler logs and continues).
/// </summary>
public interface IBookFileMetadataService {
    Task<BookTitleMetadataDto> GetTitleMetadataAsync(long bookId, CancellationToken ct = default);

    Task UpdateTitleMetadataAsync(long bookId, BookTitleMetadataDto metadata, CancellationToken ct = default);

    Task UpdateCoverAsync(long bookId, byte[] imageBytes, string mimeType, CancellationToken ct = default);

    /// <summary>
    /// Renames a single author entry within a book's file, matching the entry by the
    /// old first/last name pair (co-authors are left untouched), then re-syncs the
    /// book's metadata from the freshly written file.
    /// </summary>
    Task RenameAuthorInFileAsync(
        long bookId, AuthorNameDto oldName, AuthorNameDto newName, CancellationToken ct = default);
}
