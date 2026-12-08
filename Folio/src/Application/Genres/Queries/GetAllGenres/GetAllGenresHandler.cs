// src/Application/Genres/Queries/GetAllGenres/GetAllGenresHandler.cs

using Folio.Contracts.DTOs;
using Folio.Contracts;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Genres.Queries.GetAllGenres;

internal sealed class GetAllGenresHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetAllGenresQuery, IReadOnlyList<GenreDto>> {
    public async Task<IReadOnlyList<GenreDto>> Handle(GetAllGenresQuery request, CancellationToken ct) {
        var genres = await uow.Genres.GetAllAsync(ct);

        return genres
            .Where(g => g.Status is GenreStatus.System or GenreStatus.Verified)
            .Select(g => new GenreDto(g.GenreId, g.Code, g.GetName(languageService.CurrentLanguage), g.ParentId, g.Status, g.Books.Count))
            .ToList();
    }
}
