// src/Infrastructure/Repositories/GenreRepository.cs

using Folio.Contracts;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces.Repositories;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Repositories;

internal sealed class GenreRepository(LibraryDbContext db)
    : EfRepository<Genre>(db), IGenreRepository {
    /// <inheritdoc/>
    public async Task<IReadOnlyList<GenreMappingDto>> GetGenreMappingsAsync(
        CancellationToken ct = default) {
        // We fetch all external genres (both Unverified and already Verified) by excluding
        // core System genres and already-Aliased genres (superseded, no longer need mapping).
        var genres = await Db.Genres
            .AsNoTracking()
            .Where(g => g.Status != GenreStatus.System && g.Status != GenreStatus.Aliased)
            .Select(g => new {
                g.GenreId,
                g.ParentId,
                g.Code,
                Translations = g.Translations
                    .Select(t => new { t.LanguageCode, t.Name })
                    .ToList()
            })
            .OrderBy(g => g.Code)
            .ToListAsync(ct);

        return genres
            .Select(g => new GenreMappingDto(
                g.GenreId,
                g.ParentId,
                g.Code,
                g.Translations.ToDictionary(t => t.LanguageCode, t => t.Name)))
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<GenreParentDto>> GetVerifiableParentsAsync(
        string languageCode, CancellationToken ct = default) {
        var genres = await Db.Genres
            .AsNoTracking()
            .Where(g => g.Status == GenreStatus.System && g.ParentId == null)
            .Select(g => new {
                g.GenreId,
                g.Code,
                DisplayName = g.Translations
                                  .Where(t => t.LanguageCode == languageCode)
                                  .Select(t => t.Name)
                                  .FirstOrDefault()
                              ?? g.Translations
                                  .Where(t => t.LanguageCode == "en")
                                  .Select(t => t.Name)
                                  .FirstOrDefault()
                              ?? g.Code
            })
            .OrderBy(g => g.DisplayName)
            .ToListAsync(ct);

        return genres
            .Select(g => new GenreParentDto(g.GenreId, g.Code, g.DisplayName))
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Genre>> GetByIdsWithTranslationsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) =>
        await Db.Genres
            .Include(g => g.Translations)
            .Where(g => ids.Contains(g.GenreId))
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task ReassignBookGenreAsync(
        long fromGenreId, long toGenreId, CancellationToken ct = default) {
        var stale = await Db.Set<BookGenre>()
            .Where(bg => bg.GenreId == fromGenreId)
            .ToListAsync(ct);

        if (stale.Count == 0)
            return;

        // Books that already carry the canonical genre must not get a second join row —
        // for those, the stale link is simply dropped rather than replaced.
        var alreadyLinked = await Db.Set<BookGenre>()
            .Where(bg => bg.GenreId == toGenreId)
            .Select(bg => bg.BookId)
            .ToHashSetAsync(ct);

        var toAdd = stale
            .Where(bg => !alreadyLinked.Contains(bg.BookId))
            .Select(bg => new BookGenre(bg.BookId, toGenreId));

        Db.Set<BookGenre>().RemoveRange(stale);
        Db.Set<BookGenre>().AddRange(toAdd);
    }

    /// <inheritdoc/>
    public void AddAlias(GenreAlias alias) => Db.Set<GenreAlias>().Add(alias);
}
