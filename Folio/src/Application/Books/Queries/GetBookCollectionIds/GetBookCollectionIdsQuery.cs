// src/Application/Books/Queries/GetBookCollectionIds/GetBookCollectionIdsQuery.cs

using MediatR;

namespace Folio.Application.Books.Queries.GetBookCollectionIds;

/// <summary>
/// Returns the IDs of all collections a specific book currently belongs to.
/// Used before a book is deleted so collection book-counts can be adjusted
/// for every collection that loses an implicit (cascade) membership.
/// </summary>
public sealed record GetBookCollectionIdsQuery(long BookId) : IRequest<IReadOnlyList<long>>;
