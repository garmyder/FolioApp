// src/Application/Books/Queries/SearchBooks/SearchBooksQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.SearchBooks;

public sealed record SearchBooksQuery(string SearchTerm)
    : IRequest<IReadOnlyList<BookDto>>;
