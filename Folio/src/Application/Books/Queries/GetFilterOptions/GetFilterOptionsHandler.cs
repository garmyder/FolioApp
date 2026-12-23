// src/Application/Books/Queries/GetFilterOptions/GetFilterOptionsHandler.cs

using Folio.Core.Interfaces;
using Folio.Core.Settings;
using MediatR;

namespace Folio.Application.Books.Queries.GetFilterOptions;

internal sealed class GetFilterOptionsHandler(IUnitOfWork uow, AppSettings appSettings)
    : IRequestHandler<GetFilterOptionsQuery, FilterOptionsDto> {
    /// <inheritdoc/>
    public async Task<FilterOptionsDto> Handle(GetFilterOptionsQuery request, CancellationToken ct) {
        var ids = request.AuthorIds;

        // Sequential on purpose: a DbContext does not support parallel operations.
        var languages = await uow.Books.GetAllLanguagesAsync(ids, ct);
        var genres = await uow.Books.GetAllGenresAsync(appSettings.LanguageCode, ids, ct);
        var reading = await uow.Books.GetReadingCountersAsync(ids, ct);
        var ratings = await uow.Books.GetRatingCountersAsync(ids, ct);

        return new FilterOptionsDto(languages, genres, reading, ratings);
    }
}
