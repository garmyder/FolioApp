// src/Application/Books/Queries/GetBooksByAuthor/GetBooksByAuthorQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.GetBooksByAuthor;

public sealed record GetBooksByAuthorQuery(long AuthorId)
    : IRequest<IReadOnlyList<BookDto>>;
