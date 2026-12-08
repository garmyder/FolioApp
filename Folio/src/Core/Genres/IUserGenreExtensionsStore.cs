// Folio.Core/Genres/IUserGenreExtensionsStore.cs

using Folio.Infrastructure.Data.Seed;

namespace Folio.Core.Genres;

/// <summary>
/// Stores genre mappings the user has confirmed, independently of any single library database,
/// so they can be re-applied to every library (new or existing) instead of being re-entered each time.
/// Once loaded, also serves as an <see cref="IGenreCatalogSource"/> for seeding.
/// </summary>
public interface IUserGenreExtensionsStore : IGenreCatalogSource {
    /// <summary>Loads the current set of stored extensions into memory. Call before reading seed data from this store.</summary>
    Task LoadAsync(CancellationToken ct = default);

    /// <summary>Adds a new genre mapping, or overwrites an existing one with the same code.</summary>
    Task AddOrUpdateGenreAsync(GenreExtensionEntry entry, CancellationToken ct = default);

    /// <summary>Adds a new alias mapping, or overwrites an existing one with the same alias code.</summary>
    Task AddOrUpdateAliasAsync(GenreAliasEntry entry, CancellationToken ct = default);
}
