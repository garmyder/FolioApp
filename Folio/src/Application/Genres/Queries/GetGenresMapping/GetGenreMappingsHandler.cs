// src/Application/Genres/Queries/GetUnverifiedGenres/GetGenreMappingsHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Genres.Queries.GetGenresMapping;

internal sealed class GetGenreMappingsHandler(IUnitOfWork uow)
    : IRequestHandler<GetGenreMappingsQuery, IReadOnlyList<GenreMappingDto>> {
    public async Task<IReadOnlyList<GenreMappingDto>> Handle(
        GetGenreMappingsQuery request, CancellationToken ct) =>
        await uow.Genres.GetGenreMappingsAsync(ct);
}
