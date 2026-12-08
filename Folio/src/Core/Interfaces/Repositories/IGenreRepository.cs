// src/Core/Interfaces/Repositories/IGenreRepository.cs

using Folio.Contracts;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;

namespace Folio.Core.Interfaces.Repositories;

/// <summary>Data access contract for <see cref="Genre"/> aggregate.</summary>
public interface IGenreRepository : IRepository<Genre> {
    /// <summary>Returns all genres with <see cref="GenreStatus.Unverified"/> status,
    /// including their existing translations.</summary>
    Task<IReadOnlyList<GenreMappingDto>> GetGenreMappingsAsync(CancellationToken ct = default);

    /// <summary>Returns all top-level system genres available as parents
    /// when verifying an unrecognized genre.</summary>
    Task<IReadOnlyList<GenreParentDto>> GetVerifiableParentsAsync(
        string languageCode, CancellationToken ct = default);

    /// <summary>Returns genres by their ids, including translations collection
    /// for upsert during verification.</summary>
    Task<IReadOnlyList<Genre>> GetByIdsWithTranslationsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default);

    /// <summary>Reassigns every book currently linked to <paramref name="fromGenreId"/> so it
    /// links to <paramref name="toGenreId"/> instead — skipping books that already have the
    /// canonical genre, to avoid a duplicate join row. Used when registering a genre alias.</summary>
    Task ReassignBookGenreAsync(long fromGenreId, long toGenreId, CancellationToken ct = default);

    /// <summary>Registers a new alias mapping to a canonical genre. Persisted on the next
    /// <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    void AddAlias(GenreAlias alias);
}
