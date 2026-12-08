// Folio.Infrastructure/Data/Seed/JsonUserGenreExtensionsStore.cs

using Folio.Core.Genres;
using Folio.Core.Settings;
using Folio.Infrastructure.Settings;

namespace Folio.Infrastructure.Data.Seed;

/// <summary>
/// Persists user-confirmed genre extensions and aliases to a JSON file shared across all
/// libraries. Also acts as an <see cref="IGenreCatalogSource"/>, so <see cref="DbSeeder"/> can
/// merge these extensions into any library (new or existing) using the same pipeline as the
/// built-in catalog.
/// </summary>
public sealed class JsonUserGenreExtensionsStore : IUserGenreExtensionsStore {
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private readonly string _filePath;
    private GenreExtensionsFileDto _cache = new();

    public JsonUserGenreExtensionsStore(string? filePath = null) {
        _filePath = filePath ?? AppPaths.GenreExtensionsFile;
    }

    // ── IUserGenreExtensionsStore ────────────────────────────────────────

    public async Task LoadAsync(CancellationToken ct = default) {
        await FileLock.WaitAsync(ct);
        try {
            _cache = await ReadFileAsync(ct);
        } finally {
            FileLock.Release();
        }
    }

    public async Task AddOrUpdateGenreAsync(GenreExtensionEntry entry, CancellationToken ct = default) {
        await FileLock.WaitAsync(ct);
        try {
            var current = await ReadFileAsync(ct);

            current.Genres.RemoveAll(g => g.Code == entry.Code);
            current.Genres.Add(new GenreEntryDto {
                Code = entry.Code,
                ParentCode = entry.ParentCode,
                Translations = new Dictionary<string, string>(entry.Translations),
            });

            await WriteFileAsync(current, ct);
            _cache = current;
        } finally {
            FileLock.Release();
        }
    }

    public async Task AddOrUpdateAliasAsync(GenreAliasEntry entry, CancellationToken ct = default) {
        await FileLock.WaitAsync(ct);
        try {
            var current = await ReadFileAsync(ct);

            current.Aliases.RemoveAll(a => a.AliasCode == entry.AliasCode);
            current.Aliases.Add(new AliasEntryDto {
                AliasCode = entry.AliasCode,
                CanonicalCode = entry.CanonicalCode,
            });

            await WriteFileAsync(current, ct);
            _cache = current;
        } finally {
            FileLock.Release();
        }
    }

    // ── IGenreCatalogSource (consumed by DbSeeder) ───────────────────────

    public IReadOnlyList<(string Code, string? ParentCode)> Genres =>
        [.. _cache.Genres.Select(g => (g.Code, g.ParentCode))];

    public IReadOnlyList<(string Code, string Lang, string Name)> Translations =>
        [.. _cache.Genres.SelectMany(g => g.Translations.Select(t => (g.Code, t.Key, t.Value)))];

    public IReadOnlyList<(string AliasCode, string CanonicalCode)> Aliases =>
        [.. _cache.Aliases.Select(a => (a.AliasCode, a.CanonicalCode))];

    // ── File I/O ──────────────────────────────────────────────────────────

    private async Task<GenreExtensionsFileDto> ReadFileAsync(CancellationToken ct) =>
        await JsonFileStorage.ReadAsync<GenreExtensionsFileDto>(_filePath, ct) ?? new GenreExtensionsFileDto();

    private Task WriteFileAsync(GenreExtensionsFileDto dto, CancellationToken ct) =>
        JsonFileStorage.WriteAsync(_filePath, dto, ct);
}

// ── JSON file schema — kept internal to the assembly, separate from the public contract ──

internal sealed class GenreExtensionsFileDto {
    public List<GenreEntryDto> Genres { get; set; } = [];
    public List<AliasEntryDto> Aliases { get; set; } = [];
}

internal sealed class GenreEntryDto {
    public string Code { get; set; } = "";
    public string? ParentCode { get; set; }
    public Dictionary<string, string> Translations { get; set; } = [];
}

internal sealed class AliasEntryDto {
    public string AliasCode { get; set; } = "";
    public string CanonicalCode { get; set; } = "";
}
