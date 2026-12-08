// src/Application/Collections/Queries/GetCollectionMenuItems/GetCollectionMenuItemsQueryHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Queries.GetCollectionMenuItems;

internal sealed class GetCollectionMenuItemsQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetCollectionMenuItemsQuery, IReadOnlyList<CollectionMenuItemDto>> {
    public async Task<IReadOnlyList<CollectionMenuItemDto>> Handle(
        GetCollectionMenuItemsQuery request, CancellationToken ct) {
        var collections = await uow.Collections.GetAllWithBookCountAsync(ct);
        return collections.Select(c => new CollectionMenuItemDto(c.CollectionId, c.Name)).ToList();
    }
}
