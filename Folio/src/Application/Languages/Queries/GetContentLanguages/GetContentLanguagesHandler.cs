// src/Application/Languages/Queries/GetContentLanguages/GetContentLanguagesHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Languages.Queries.GetContentLanguages;

internal sealed class GetContentLanguagesHandler(IUnitOfWork uow)
    : IRequestHandler<GetContentLanguagesQuery, IReadOnlyList<LanguageDto>> {
    public async Task<IReadOnlyList<LanguageDto>> Handle(
        GetContentLanguagesQuery request, CancellationToken ct) =>
        await uow.Books.GetAllLanguagesAsync(ct: ct); // whole library, no author scope
}
