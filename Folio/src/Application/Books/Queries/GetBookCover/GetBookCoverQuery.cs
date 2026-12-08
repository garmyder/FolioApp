// src/Application/Books/Queries/GetBookCover/GetBookCoverQuery.cs

using MediatR;

namespace Folio.Application.Books.Queries.GetBookCover;

public sealed record GetBookCoverQuery(long BookId) : IRequest<byte[]?>;
