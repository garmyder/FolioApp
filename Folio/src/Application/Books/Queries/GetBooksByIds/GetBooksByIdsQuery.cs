// src/Application/Books/Queries/GetBooksByIds/GetBooksByIdsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.GetBooksByIds;

public sealed record GetBooksByIdsQuery(IReadOnlyList<long> BookIds) : IRequest<IReadOnlyList<BookDto>>;
