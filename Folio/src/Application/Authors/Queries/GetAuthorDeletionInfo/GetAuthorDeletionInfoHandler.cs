// src/Application/Authors/Queries/GetAuthorDeletionInfo/GetAuthorDeletionInfoHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Authors.Queries.GetAuthorDeletionInfo;

internal sealed class GetAuthorDeletionInfoHandler(IUnitOfWork uow)
    : IRequestHandler<GetAuthorDeletionInfoQuery, AuthorDeletionInfoDto?> {
    public async Task<AuthorDeletionInfoDto?> Handle(GetAuthorDeletionInfoQuery request, CancellationToken ct) {
        var cluster = await uow.Authors.GetDeletionClusterAsync(request.AuthorId, ct);
        if (cluster is null) return null;

        var safe = cluster.CoAuthors.Where(c => c.IsSafeToDelete)
            .Select(ToDto).ToList();
        var risky = cluster.CoAuthors.Where(c => !c.IsSafeToDelete)
            .Select(ToDto).ToList();

        return new AuthorDeletionInfoDto(cluster.SoleAuthoredBookCount, safe, risky);
    }

    private static CoAuthorImpactDto ToDto(Folio.Core.Interfaces.Repositories.CoAuthorClusterEntry c) =>
        new(c.AuthorId, c.Name, c.SharedBookCount, c.TotalBookCount);
}
