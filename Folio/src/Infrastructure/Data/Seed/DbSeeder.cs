// Folio.Infrastructure/Data/Seed/DbSeeder.cs

using Folio.Contracts;
using Folio.Core.Domain;
using Folio.Core.Genres;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Data.Seed;

public static class DbSeeder {
    private readonly record struct AliasRow(string AliasCode, long GenreId);

    /// <summary>
    /// Seeds built-in reference genres/languages and syncs user-confirmed genre extensions.
    /// Safe to call repeatedly (e.g. on every library open) — all steps are idempotent.
    /// </summary>
    public static async Task SeedAsync(LibraryDbContext db, IUserGenreExtensionsStore? userExtensionsStore = null) {
        var extensionsStore = userExtensionsStore ?? new JsonUserGenreExtensionsStore();
        await extensionsStore.LoadAsync();

        var builtIn = new StaticGenreCatalogSource();

        await SeedGenresAsync(db, [builtIn]);
        await SyncUserGenresAsync(db, extensionsStore, builtIn);
        await SeedGenreAliasesAsync(db, builtIn, extensionsStore);
        await SeedLanguagesAsync(db);
    }

    // ── Genres ────────────────────────────────────────────────────────────

    private static async Task SeedGenresAsync(LibraryDbContext db, IReadOnlyList<IGenreCatalogSource> sources) {
        var existingGenres = await db.Genres
            .AsNoTracking()
            .ToDictionaryAsync(g => g.Code);

        foreach (var source in sources) {
            foreach (var (code, parentCode) in source.Genres) {
                if (existingGenres.ContainsKey(code))
                    continue;

                long? parentId = parentCode is not null
                    ? (await db.Genres.FirstAsync(g => g.Code == parentCode)).GenreId
                    : null;

                var genre = new Genre(code, parentId);
                db.Genres.Add(genre);
                await db.SaveChangesAsync();

                existingGenres[code] = genre;
            }
        }

        // Refresh with generated IDs before seeding translations
        existingGenres = await db.Genres
            .AsNoTracking()
            .ToDictionaryAsync(g => g.Code);

        var translationKeys = await db.Set<GenreTranslation>()
            .AsNoTracking()
            .Select(t => $"{t.GenreId}:{t.LanguageCode}")
            .ToHashSetAsync();

        var updated = false;
        foreach (var source in sources) {
            foreach (var (code, lang, name) in source.Translations) {
                var genre = existingGenres[code];
                var key = $"{genre.GenreId}:{lang}";

                if (translationKeys.Contains(key))
                    continue;

                db.Add(new GenreTranslation(genre.GenreId, lang, name));
                translationKeys.Add(key);
                updated = true;
            }
        }

        if (updated)
            await db.SaveChangesAsync();
    }

    /// <summary>
    /// Applies user-confirmed genres from the shared JSON file. Unlike the built-in catalog this is an
    /// upsert: the file is the source of truth for genres the user has confirmed, so a manual edit
    /// reaches every library on its next open. Aliased genres and codes owned by the built-in
    /// catalog are never touched.
    /// </summary>
    private static async Task SyncUserGenresAsync(
        LibraryDbContext db, IGenreCatalogSource source, IGenreCatalogSource builtIn) {
        var builtInCodes = builtIn.Genres.Select(g => g.Code).ToHashSet();

        var genres = await db.Genres
            .Include(g => g.Translations)
            .ToDictionaryAsync(g => g.Code);

        var applied = new HashSet<string>();

        // An alias supersedes a genre entry with the same code (a genre re-registered as an alias keeps
        // its old entry in the file), so such codes are not restored as genres.
        var aliasCodes = source.Aliases
            .Select(a => a.AliasCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pending = source.Genres
            .Where(g => !aliasCodes.Contains(g.Code))
            .ToList();

        // A parent may follow its child in the file (an edited entry is re-appended), so resolve in passes.
        while (pending.Count > 0) {
            var resolvable = pending
                .Where(e => e.ParentCode is null || genres.ContainsKey(e.ParentCode))
                .ToList();

            if (resolvable.Count == 0)
                break; // the rest reference a missing parent — left unapplied

            foreach (var (code, parentCode) in resolvable) {
                long? parentId = parentCode is null ? null : genres[parentCode].GenreId;

                if (!genres.TryGetValue(code, out var genre)) {
                    genre = Genre.CreateVerified(code, parentId);
                    db.Genres.Add(genre);
                    genres[code] = genre;
                } else if (genre.Status == GenreStatus.Aliased || builtInCodes.Contains(code)) {
                    continue; // superseded by an alias, or owned by the built-in catalog
                } else {
                    if (parentId is { } id)
                        genre.SetParent(id);
                    genre.RestoreAsVerified();
                }

                applied.Add(code);
            }

            await db.SaveChangesAsync(); // assigns ids, so new genres can be parents in the next pass
            pending.RemoveAll(resolvable.Contains);
        }

        foreach (var (code, lang, name) in source.Translations) {
            if (!applied.Contains(code))
                continue;

            var genre = genres[code];
            var existing = genre.Translations.FirstOrDefault(t => t.LanguageCode == lang);

            if (existing is null)
                genre.Translations.Add(GenreTranslation.CreateForNewGenre(genre, lang, name));
            else if (existing.Name != name)
                existing.UpdateName(name);
        }

        await db.SaveChangesAsync();
    }

    // ── Aliases ───────────────────────────────────────────────────────────

    /// <summary>
    /// Seeds genre aliases. Built-in aliases are insert-only; the user file is the source of truth for
    /// aliases the user confirmed, so it also re-points an existing alias to a corrected genre.
    /// Books already imported keep their genre — only the alias table (future imports) changes.
    /// </summary>
    private static async Task SeedGenreAliasesAsync(
        LibraryDbContext db, IGenreCatalogSource builtIn, IGenreCatalogSource user) {
        var aliases = await db.Set<GenreAlias>()
            .AsNoTracking()
            .Select(a => new AliasRow(a.AliasCode, a.GenreId))
            .ToDictionaryAsync(a => a.AliasCode, StringComparer.OrdinalIgnoreCase);

        var genreByCode = await db.Genres
            .AsNoTracking()
            .ToDictionaryAsync(g => g.Code);

        (IGenreCatalogSource Source, bool Overwrite)[] sources = [(builtIn, false), (user, true)];

        var added = false;
        foreach (var (source, overwrite) in sources) {
            foreach (var (aliasCode, canonicalCode) in source.Aliases) {
                if (!genreByCode.TryGetValue(canonicalCode, out var target))
                    continue; // canonical genre not seeded yet — skip

                if (!aliases.TryGetValue(aliasCode, out var existing)) {
                    db.Add(new GenreAlias(aliasCode, target.GenreId));
                    aliases[aliasCode] = new AliasRow(aliasCode, target.GenreId);
                    added = true;
                } else if (overwrite && existing.GenreId != target.GenreId) {
                    var storedCode = existing.AliasCode; // stored casing, so the SQL comparison is exact
                    var targetId = target.GenreId;

                    await db.Set<GenreAlias>()
                        .Where(a => a.AliasCode == storedCode)
                        .ExecuteUpdateAsync(s => s.SetProperty(a => a.GenreId, targetId));

                    aliases[aliasCode] = existing with { GenreId = targetId };
                }
            }
        }

        if (added)
            await db.SaveChangesAsync();
    }

    // ── Languages ─────────────────────────────────────────────────────────

    private static async Task SeedLanguagesAsync(LibraryDbContext db) {
        var existingCodes = await db.Languages
            .AsNoTracking()
            .Select(x => x.Code)
            .ToHashSetAsync();

        var updated = false;
        foreach (var (code, name) in LanguageSeed.Languages) {
            if (existingCodes.Contains(code))
                continue;

            db.Languages.Add(new Language(code, name));
            updated = true;
        }

        if (updated)
            await db.SaveChangesAsync();
    }
}
