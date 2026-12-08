// src/Application/Books/Queries/GetAllBooks/GetAllBooksQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.GetAllBooks;

public sealed record GetAllBooksQuery : IRequest<IReadOnlyList<BookDto>>;
