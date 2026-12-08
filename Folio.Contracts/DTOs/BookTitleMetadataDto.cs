// Folio.Contracts/DTOs/BookTitleMetadataDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// Editable book metadata as stored in the source file's title-info block (e.g. FB2 &lt;title-info&gt;),
/// as opposed to the cached, DB-resolved projection exposed by IBookCatalogApi.
/// Authors here are written to the file as-is and do not affect Book.Authors associations in the DB —
/// see IBookMetadataApi.RenameAuthorAsync for identity-safe author renaming.
/// </summary>
public sealed record BookTitleMetadataDto(
    string Title,
    IReadOnlyList<AuthorNameDto> Authors,
    IReadOnlyList<string> Genres,
    string? Language,
    string? SeriesName,
    string? SeriesNumber,
    string? Date,
    string? Annotation);
