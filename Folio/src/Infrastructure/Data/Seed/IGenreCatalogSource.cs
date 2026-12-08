// Folio.Infrastructure/Data/Seed/IGenreCatalogSource.cs

namespace Folio.Infrastructure.Data.Seed;

/// <summary>
/// Provides a set of genres, their translations, and known aliases to be merged into the library database.
/// Implementations may back this data with compiled-in reference data or with a user-editable store.
/// </summary>
public interface IGenreCatalogSource {
    /// <summary>Genres to seed, ordered so that parents always appear before their children.</summary>
    IReadOnlyList<(string Code, string? ParentCode)> Genres { get; }

    /// <summary>Per-language display names for genres, keyed by genre code.</summary>
    IReadOnlyList<(string Code, string Lang, string Name)> Translations { get; }

    /// <summary>Alternative genre codes mapped to a canonical genre code.</summary>
    IReadOnlyList<(string AliasCode, string CanonicalCode)> Aliases { get; }
}
