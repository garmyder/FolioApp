// Folio.Infrastructure/Services/LookupCache.cs

using Folio.Core.Domain;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <summary>
/// In-memory cache for lookup entities (genres, languages, series)
/// used during a single import session to avoid redundant DB round-trips.
///
/// Genre resolution order:
///   1. In-memory cache — preloaded via CreateAsync with all existing Genres
///      (by Code) and GenreAliases (by AliasCode, pre-resolved to canonical Genre)
///   2. Create a new unverified Genre (staged via EF change tracker, NO SaveChangesAsync)
///
/// Language / Series still call SaveChangesAsync immediately so EF can assign PKs
/// before they are referenced by Book. Genres avoid this by using EF navigation
/// properties — the FK is resolved by EF at the final SaveChangesAsync.
/// </summary>
internal sealed class LookupCache {
    private readonly LibraryDbContext _db;
    private readonly ILogger<LookupCache> _logger;

    // key: normalized code → cached Genre (preloaded from Genres/GenreAliases,
    // or a newly staged, unsaved entity created this session)
    private readonly Dictionary<string, Genre> _genres;

    private readonly Dictionary<string, long> _langs =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, long> _series =
        new(StringComparer.OrdinalIgnoreCase);

    private LookupCache(LibraryDbContext db, ILogger<LookupCache> logger, Dictionary<string, Genre> genres) {
        _db = db;
        _logger = logger;
        _genres = genres;
    }

    /// <summary>
    /// Preloads every Genre (by Code) and every GenreAlias (by AliasCode, resolved to its
    /// canonical Genre) with two queries total — eliminates the per-genre-code round-trip
    /// that previously ran once per distinct code encountered during import.
    /// </summary>
    public static async Task<LookupCache> CreateAsync(
        LibraryDbContext db, ILogger<LookupCache> logger, CancellationToken ct) {
        var genres = new Dictionary<string, Genre>(StringComparer.OrdinalIgnoreCase);

        foreach (var genre in await db.Genres.ToListAsync(ct))
            genres.TryAdd(genre.Code, genre);

        var aliases = await db.Set<GenreAlias>().Include(a => a.Genre).ToListAsync(ct);
        foreach (var alias in aliases)
            genres.TryAdd(alias.AliasCode, alias.Genre);

        return new LookupCache(db, logger, genres);
    }

    // ── Genres ────────────────────────────────────────────────────────────

    public async Task<List<Genre>> GetGenresAsync(
        IReadOnlyList<string>? codes, CancellationToken ct) {
        var result = new List<Genre>();
        if (codes is not { Count: > 0 }) return result;

        foreach (var code in codes) {
            if (string.IsNullOrWhiteSpace(code)) continue;

            var genre = await ResolveGenreAsync(code.Trim(), ct);
            if (genre is not null)
                result.Add(genre);
        }

        return result;
    }

    /// <summary>
    /// Resolves a single normalized code against the preloaded cache (Genres + GenreAliases),
    /// creating a new unverified genre when neither matches.
    /// </summary>
    private async Task<Genre?> ResolveGenreAsync(string key, CancellationToken ct) {
        if (_genres.TryGetValue(key, out var cached))
            return cached;

        var genre = Genre.CreateUnverified(key);
        _db.Genres.Add(genre);

        await AddStubTranslationsAsync(genre, ct);

        _logger.LogInformation("New unverified genre '{Code}' staged for import", key);

        return Cache(key, genre);
    }

    private async Task AddStubTranslationsAsync(Genre genre, CancellationToken ct) {
        var languageCodes = await _db.Languages
            .AsNoTracking()
            .Select(l => l.Code)
            .ToListAsync(ct);

        foreach (var langCode in languageCodes) {
            var translation = GenreTranslation.CreateForNewGenre(genre, langCode, genre.Code);
            _db.Add(translation);
        }
    }

    private Genre Cache(string key, Genre genre) {
        _genres[key] = genre;
        return genre;
    }

    // ── Languages ─────────────────────────────────────────────────────────

    public async Task<long?> GetOrCreateLanguageIdAsync(string? code, CancellationToken ct) {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var key = code.Trim();

        if (_langs.TryGetValue(key, out var id)) return id;

        var entity = await _db.Languages.FirstOrDefaultAsync(l => l.Code == key, ct);
        if (entity is not null) return _langs[key] = entity.LanguageId;

        entity = (await _db.Languages.AddAsync(new Language(key, key), ct)).Entity;
        await _db.SaveChangesAsync(ct);

        return _langs[key] = entity.LanguageId;
    }

    // ── Series ────────────────────────────────────────────────────────────

    public async Task<long?> GetOrCreateSeriesIdAsync(string? name, CancellationToken ct) {
        if (string.IsNullOrWhiteSpace(name)) return null;

        var key = name.Trim();
        if (_series.TryGetValue(key, out var id)) return id;

        var entity = await _db.Series
            .FirstOrDefaultAsync(s => s.SeriesName.ToLower() == key.ToLower(), ct);
        if (entity is not null) return _series[entity.SeriesName] = entity.SeriesId;

        entity = (await _db.Series.AddAsync(new Series(key), ct)).Entity;
        await _db.SaveChangesAsync(ct);

        return _series[entity.SeriesName] = entity.SeriesId;
    }
}
