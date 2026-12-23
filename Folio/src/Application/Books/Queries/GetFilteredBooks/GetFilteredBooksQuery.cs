// src/Application/Books/Queries/GetFilteredBooks/GetFilteredBooksQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.GetFilteredBooks;

public sealed record GetFilteredBooksQuery(
    IReadOnlyList<string> Languages,
    IReadOnlyList<string> Genres,
    bool IncludeSubgenres,
    string? ReadingStatus = null, // "Read", "Unread" or null
    string? RatingCode = null,    // A BookRating name (e.g. "Excellent"), "Unrated" or null
    IReadOnlyList<long>? AuthorIds = null // null means the whole library
) : IRequest<IReadOnlyList<BookDto>>;
