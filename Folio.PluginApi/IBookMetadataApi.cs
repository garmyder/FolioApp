// Folio.PluginApi/IBookMetadataApi.cs

using Folio.Contracts.DTOs;

namespace Folio.PluginApi;

/// <summary>
/// Read/write access to book metadata, routed through Application-layer commands
/// so existing validation and domain events still apply.
/// </summary>
public interface IBookMetadataApi {
    Task<BookTitleMetadataDto> GetTitleMetadataAsync(long bookId, CancellationToken ct = default);

    Task<OperationResult> UpdateTitleMetadataAsync(
        long bookId, BookTitleMetadataDto metadata, CancellationToken ct = default);

    Task<BatchOperationResult> UpdateTitleMetadataBatchAsync(
        IReadOnlyDictionary<long, BookTitleMetadataDto> updates, CancellationToken ct = default);

    /// <summary>
    /// Renames a known Author entity directly by id, bypassing any name-based resolution.
    /// Use this instead of relying on BookTitleMetadataDto.Authors to change DB-side author identity.
    /// </summary>
    Task<OperationResult> RenameAuthorAsync(
        long authorId, string firstName, string lastName, string? middleName, CancellationToken ct = default);

    /// <summary>
    /// Deletes an author and all their books from the library.
    /// </summary>
    Task<OperationResult> DeleteAuthorAsync(long authorId, CancellationToken ct = default);

    Task<OperationResult> UpdateCoverAsync(
        long bookId, byte[] imageBytes, string mimeType, CancellationToken ct = default);
}
