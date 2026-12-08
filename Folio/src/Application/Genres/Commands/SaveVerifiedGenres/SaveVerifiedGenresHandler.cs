// src/Application/Genres/Commands/SaveVerifiedGenres/SaveVerifiedGenresHandler.cs

using Folio.Core.Domain;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Genres.Commands.SaveVerifiedGenres;

internal sealed class SaveVerifiedGenresHandler(IUnitOfWork uow)
    : IRequestHandler<SaveVerifiedGenresCommand> {
    public async Task Handle(SaveVerifiedGenresCommand request, CancellationToken ct) {
        var itemsWithParent = request.Items
            .Where(i => i.ParentId.HasValue)
            .ToList();

        if (itemsWithParent.Count == 0) return;

        var ids = itemsWithParent.Select(i => i.GenreId).ToList();
        var genres = await uow.Genres.GetByIdsWithTranslationsAsync(ids, ct);

        foreach (var item in itemsWithParent) {
            var genre = genres.FirstOrDefault(g => g.GenreId == item.GenreId);
            if (genre is null) continue;

            genre.SetParent(item.ParentId!.Value);
            genre.Verify();
            UpsertTranslations(genre, item.Translations);
        }

        await uow.SaveChangesAsync(ct);
    }

    private static void UpsertTranslations(
        Genre genre, IReadOnlyDictionary<string, string> incoming) {
        foreach (var (langCode, name) in incoming) {
            if (string.IsNullOrWhiteSpace(name)) continue;

            var existing = genre.Translations
                .FirstOrDefault(t => t.LanguageCode == langCode);

            if (existing is not null)
                existing.UpdateName(name);
            else
                genre.Translations.Add(
                    GenreTranslation.CreateForNewGenre(genre, langCode, name));
        }
    }
}
