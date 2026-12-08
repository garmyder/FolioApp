// src/Application/Books/Queries/GetBookCollectionIds/GetBookCollectionIdsHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetBookCollectionIds;

/// <inheritdoc cref="GetBookCollectionIdsQuery"/>
internal sealed class GetBookCollectionIdsHandler(IUnitOfWork uow)
    : IRequestHandler<GetBookCollectionIdsQuery, IReadOnlyList<long>> {
    public Task<IReadOnlyList<long>> Handle(GetBookCollectionIdsQuery request, CancellationToken ct) =>
        uow.Books.GetBookCollectionIdsAsync(request.BookId, ct);
}
