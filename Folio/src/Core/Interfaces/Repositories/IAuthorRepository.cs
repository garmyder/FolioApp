// src/Core/Interfaces/Repositories/IAuthorRepository.cs

using Folio.Core.Domain;

namespace Folio.Core.Interfaces.Repositories;

public interface IAuthorRepository : IRepository<Author> {
    Task<IReadOnlyList<AuthorWithBookCount>> GetAllWithBookCountAsync(CancellationToken ct = default);
    Task<Author?> GetWithBooksAsync(long authorId, CancellationToken ct = default);

    Task<IReadOnlyList<long>> DeleteOrphanedAsync(
        IReadOnlyList<long> candidateAuthorIds, CancellationToken ct = default);

    /// <summary>
    /// Reassigns every book from <paramref name="sourceAuthorId"/> to <paramref name="targetAuthorId"/>
    /// and deletes the now-orphaned source author. Does not persist changes —
    /// caller must invoke <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// Returns pre-deletion name snapshots and per-book impact so callers can
    /// additionally sync the physical files of affected books.
    /// </summary>
    Task<AuthorMergeResult> MergeAsync(long sourceAuthorId, long targetAuthorId, CancellationToken ct = default);

    /// <summary>Loads multiple authors by id in a single query.</summary>
    Task<IReadOnlyList<Author>> GetByIdsAsync(IReadOnlyList<long> ids, CancellationToken ct = default);

    /// <summary>
    /// Analyzes the deletion impact of <paramref name="authorId"/>: how many of their
    /// books they solely own, and every co-author found across those books, each tagged
    /// with their total book count so the caller can distinguish "only appears here"
    /// (safe to cascade-delete) from "has independent work" (risky — opt-in only).
    /// Returns null if the author does not exist.
    /// </summary>
    Task<AuthorDeletionCluster?> GetDeletionClusterAsync(long authorId, CancellationToken ct = default);
}

/// <summary>Result of <see cref="IAuthorRepository.GetDeletionClusterAsync"/>.</summary>
public sealed record AuthorDeletionCluster(
    int SoleAuthoredBookCount,
    IReadOnlyList<CoAuthorClusterEntry> CoAuthors);

/// <summary>A co-author found on at least one book shared with the author being analyzed.</summary>
public sealed record CoAuthorClusterEntry(
    long AuthorId,
    string Name,
    int TotalBookCount,
    int SharedBookCount) {
    /// <summary>True when every book of this author is also shared with the target — safe to cascade-delete.</summary>
    public bool IsSafeToDelete => TotalBookCount == SharedBookCount;
}
