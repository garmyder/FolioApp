// src/Infrastructure/Repositories/AuthorRepository.cs

using Folio.Core.Domain;
using Folio.Core.Interfaces.Repositories;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Repositories;

internal sealed class AuthorRepository(LibraryDbContext db)
    : EfRepository<Author>(db), IAuthorRepository {

    /// <inheritdoc/>
    public async Task<IReadOnlyList<AuthorWithBookCount>> GetAllWithBookCountAsync(CancellationToken ct = default)
        => await Db.Authors
            .AsNoTracking()
            .OrderBy(a => a.LastName)
            .ThenBy(a => a.FirstName)
            // a.Books.Count translates to a COUNT subquery — no book columns (incl. Cover) are fetched
            .Select(a => new AuthorWithBookCount( a.AuthorId, a.FirstName, a.LastName, a.MiddleName, a.Books.Count, a.Rating))
            .ToListAsync(ct);

    public async Task<Author?> GetWithBooksAsync(long authorId, CancellationToken ct = default)
        => await Db.Authors
            .Include(a => a.Books).ThenInclude(b => b.Series)
            .Include(a => a.Books).ThenInclude(b => b.Genres).ThenInclude(bg => bg.Genre).ThenInclude(g => g.Translations)
            .Include(a => a.Books).ThenInclude(b => b.Language)
            .Include(a => a.Books).ThenInclude(b => b.Tags)
            .Include(a => a.Books).ThenInclude(b => b.BookCollections).ThenInclude(bc => bc.Collection)
            .FirstOrDefaultAsync(a => a.AuthorId == authorId, ct);

    public async Task<IReadOnlyList<long>> DeleteOrphanedAsync(
        IReadOnlyList<long> candidateAuthorIds, CancellationToken ct = default) {
        if (candidateAuthorIds.Count == 0) return [];

        var orphanedIds = await Db.Authors
            .Where(a => candidateAuthorIds.Contains(a.AuthorId) && !a.Books.Any())
            .Select(a => a.AuthorId).ToListAsync(ct);

        if (orphanedIds.Count == 0) return [];

        await Db.Authors.Where(a => orphanedIds.Contains(a.AuthorId)).ExecuteDeleteAsync(ct);
        return orphanedIds;
    }

    /// <inheritdoc/>
    public async Task<AuthorMergeResult> MergeAsync(
        long sourceAuthorId, long targetAuthorId, CancellationToken ct = default) {
        if (sourceAuthorId == targetAuthorId)
            throw new ArgumentException("Source and target authors must differ.", nameof(targetAuthorId));

        var target = await Db.Authors.FindAsync([targetAuthorId], ct)
                     ?? throw new KeyNotFoundException($"Target author {targetAuthorId} was not found.");
        var source = await Db.Authors.FindAsync([sourceAuthorId], ct)
                     ?? throw new KeyNotFoundException($"Source author {sourceAuthorId} was not found.");

        // Captured before the source entity is deleted below — the caller needs these
        // names to locate and rewrite the matching <author> tag in each affected file.
        var sourceSnapshot = new AuthorNameSnapshot(source.FirstName, source.LastName, source.MiddleName);
        var targetSnapshot = new AuthorNameSnapshot(target.FirstName, target.LastName, target.MiddleName);

        var affectedBooks = await Db.Books
            .Include(b => b.Authors)
            .Where(b => b.Authors.Any(a => a.AuthorId == sourceAuthorId))
            .ToListAsync(ct);

        // The target's own books (not shared with the source) tell the caller where the target's
        // folder is. Read before any change — after the merge they are mixed with the moved books.
        var targetOwnFilePaths = await Db.Books
            .Where(b => b.Authors.Any(a => a.AuthorId == targetAuthorId)
                        && b.Authors.All(a => a.AuthorId != sourceAuthorId))
            .Select(b => b.FilePath)
            .ToListAsync(ct);

        var impacts = new List<AuthorMergeBookImpact>(affectedBooks.Count);

        foreach (var book in affectedBooks) {
            var targetAlreadyPresent = book.Authors.Any(a => a.AuthorId == targetAuthorId);

            book.Authors.Remove(source);
            if (!targetAlreadyPresent) {
                book.Authors.Add(target);
            }

            impacts.Add(new AuthorMergeBookImpact( book.BookId, book.Format, targetAlreadyPresent, book.FilePath));
        }

        Db.Authors.Remove(source);

        return new AuthorMergeResult(sourceSnapshot, targetSnapshot, impacts, targetOwnFilePaths);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Author>> GetByIdsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) =>
        await Db.Authors.Where(a => ids.Contains(a.AuthorId)).ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<AuthorDeletionCluster?> GetDeletionClusterAsync(long authorId, CancellationToken ct = default) {
        if (!await Db.Authors.AnyAsync(a => a.AuthorId == authorId, ct))
            return null;

        var authorBookIds = await Db.Books
            .Where(b => b.Authors.Any(a => a.AuthorId == authorId))
            .Select(b => b.BookId)
            .ToListAsync(ct);

        var soleAuthoredCount = await Db.Books
            .CountAsync(b => authorBookIds.Contains(b.BookId) && b.Authors.Count == 1, ct);

        // Projected as an anonymous type first — Author.Name is a computed C# property
        // and cannot be translated into SQL, so name formatting happens client-side after ToListAsync.
        var raw = await Db.Authors
            .Where(a => a.AuthorId != authorId && a.Books.Any(b => authorBookIds.Contains(b.BookId)))
            .Select(a => new {
                a.AuthorId, a.FirstName, a.LastName, a.MiddleName,
                TotalBooks = a.Books.Count,
                SharedBooks = a.Books.Count(b => authorBookIds.Contains(b.BookId))
            })
            .ToListAsync(ct);

        var coAuthors = raw
            .Select(x => new CoAuthorClusterEntry(
                x.AuthorId,
                Author.FormatName(x.FirstName, x.LastName, x.MiddleName),
                x.TotalBooks,
                x.SharedBooks))
            .OrderBy(c => c.Name)
            .ToList();

        return new AuthorDeletionCluster(soleAuthoredCount, coAuthors);
    }
}
