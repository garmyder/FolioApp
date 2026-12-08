// src/Application/Books/Queries/GetBookCount/GetBookCountHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetBookCount;

internal sealed class GetBookCountHandler(IUnitOfWork uow)
    : IRequestHandler<GetBookCountQuery, int> {
    public Task<int> Handle(GetBookCountQuery request, CancellationToken ct) =>
        uow.Books.GetTotalCountAsync(ct);
}
