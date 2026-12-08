// src/Application/Books/Queries/FindExistingBooks/FindExistingBooksQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.FindExistingBooks;

/// <summary>
/// Asks which of the given books the library already has. The answer holds one flag per key, in the order of the keys.
/// </summary>
public sealed record FindExistingBooksQuery(IReadOnlyList<BookKey> Keys) : IRequest<IReadOnlyList<bool>>;
