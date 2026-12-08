// src/Application/Books/Queries/GetFilterOptions/GetFilterOptionsHandler.cs

using Folio.Core.Interfaces;
using Folio.Core.Settings;
using MediatR;

namespace Folio.Application.Books.Queries.GetFilterOptions;

internal sealed class GetFilterOptionsHandler(IUnitOfWork uow, AppSettings appSettings)
    : IRequestHandler<GetFilterOptionsQuery, FilterOptionsDto> {
    public async Task<FilterOptionsDto> Handle(
        GetFilterOptionsQuery request, CancellationToken ct) {
        var languagesTask = uow.Books.GetAllLanguagesAsync(ct);
        var genresTask = uow.Books.GetAllGenresAsync(appSettings.LanguageCode, ct);

        // Counters are computed with dedicated GROUP BY queries instead of loading
        // the full book graph (Authors/Genres/Series/...) just to count two scalar fields.
        var readingTask = uow.Books.GetReadingCountersAsync(ct);
        var ratingTask = uow.Books.GetRatingCountersAsync(ct);

        await Task.WhenAll(languagesTask, genresTask, readingTask, ratingTask);

        return new FilterOptionsDto(
            await languagesTask,
            await genresTask,
            await readingTask,
            await ratingTask);
    }
}
