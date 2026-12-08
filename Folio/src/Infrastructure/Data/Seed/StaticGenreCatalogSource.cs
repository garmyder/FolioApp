// Folio.Infrastructure/Data/Seed/StaticGenreCatalogSource.cs

namespace Folio.Infrastructure.Data.Seed;

/// <summary>Genre catalog source backed by the compiled-in reference data (<see cref="GenreSeed"/>, <see cref="GenreAliasesSeed"/>).</summary>
internal sealed class StaticGenreCatalogSource : IGenreCatalogSource {
    public IReadOnlyList<(string Code, string? ParentCode)> Genres => GenreSeed.Genres;

    public IReadOnlyList<(string Code, string Lang, string Name)> Translations => GenreSeed.Translations;

    public IReadOnlyList<(string AliasCode, string CanonicalCode)> Aliases => GenreAliasesSeed.Aliases;
}
