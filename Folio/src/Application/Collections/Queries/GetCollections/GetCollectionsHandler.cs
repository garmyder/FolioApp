// src/Application/Collections/Queries/GetCollections/GetCollectionsHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Queries.GetCollections;

internal sealed class GetCollectionsHandler(IUnitOfWork uow)
    : IRequestHandler<GetCollectionsQuery, IReadOnlyList<CollectionDto>> {
    public Task<IReadOnlyList<CollectionDto>> Handle(GetCollectionsQuery request, CancellationToken ct) =>
        uow.Collections.GetAllWithBookCountAsync(ct);
}
