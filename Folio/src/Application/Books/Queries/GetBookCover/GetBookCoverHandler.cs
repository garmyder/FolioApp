// src/Application/Books/Queries/GetBookCover/GetBookCoverHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetBookCover;

internal sealed class GetBookCoverHandler(IUnitOfWork uow)
    : IRequestHandler<GetBookCoverQuery, byte[]?> {
    public Task<byte[]?> Handle(GetBookCoverQuery request, CancellationToken ct) =>
        uow.Books.GetCoverAsync(request.BookId, ct);
}
