// src/Application/Common/DTOs/BookDto.cs

namespace Folio.Contracts.DTOs;

public sealed record BookDto(
    long BookId,
    string Title,
    BookFormat Format,
    string? Genres,
    string? Language,
    string? SeriesName,
    string? SeriesNumber,
    bool Read,
    BookRating? Rate,
    string? Annotation,
    byte[]? Cover,
    string AuthorName,
    IReadOnlyList<long> AuthorIds,
    IReadOnlyList<CollectionMenuItemDto> Collections,
    IReadOnlyList<GenreRefDto>? GenreItems = null,
    string? FilePath = null);
