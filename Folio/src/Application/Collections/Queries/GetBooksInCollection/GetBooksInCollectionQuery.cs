// src/Application/Collections/Queries/GetBooksInCollection/GetBooksInCollectionQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Collections.Queries.GetBooksInCollection;

/// <summary>
/// Returns the books that belong to the specified collection,
/// shaped as <see cref="BookDto"/> for direct use by <c>BooksListVm.UpdateBooks</c>.
/// </summary>
public sealed record GetBooksInCollectionQuery(long CollectionId) : IRequest<IReadOnlyList<BookDto>>;
