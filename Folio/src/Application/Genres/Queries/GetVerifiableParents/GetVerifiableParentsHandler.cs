// src/Application/Genres/Queries/GetVerifiableParents/GetVerifiableParentsHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Genres.Queries.GetVerifiableParents;

internal sealed class GetVerifiableParentsHandler(IUnitOfWork uow)
    : IRequestHandler<GetVerifiableParentsQuery, IReadOnlyList<GenreParentDto>> {
    public async Task<IReadOnlyList<GenreParentDto>> Handle(
        GetVerifiableParentsQuery request, CancellationToken ct) =>
        await uow.Genres.GetVerifiableParentsAsync(request.LanguageCode, ct);
}
