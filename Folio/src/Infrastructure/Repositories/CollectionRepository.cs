// src/Infrastructure/Repositories/CollectionRepository.cs

using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces.Repositories;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Repositories;

internal sealed class CollectionRepository(LibraryDbContext db)
    : EfRepository<Collection>(db), ICollectionRepository {
    /// <summary>Base query with book navigation properties loaded.</summary>
    private IQueryable<Book> BooksWithRelations => Db.Books
        .Include(b => b.Authors)
        .Include(b => b.Series)
        .Include(b => b.Genres)
        .ThenInclude(bg => bg.Genre)
        .ThenInclude(g => g.Translations)
        .Include(b => b.BookCollections)
        .ThenInclude(bc => bc.Collection)
        .Include(b => b.Language);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<CollectionDto>> GetAllWithBookCountAsync(CancellationToken ct = default) =>
        await Db.Set<Collection>()
            .OrderBy(c => c.Name)
            .Select(c => new CollectionDto(
                c.CollectionId,
                c.Name,
                c.Description,
                c.BookCollections.Count))
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> GetBooksInCollectionAsync(
        long collectionId, CancellationToken ct = default) {
        var books = await BooksWithRelations
            .AsSplitQuery()
            .Where(b => b.BookCollections.Any(bc => bc.CollectionId == collectionId))
            .OrderBy(b => b.SeriesId)
            .ThenBy(b => b.SeriesNumber)
            .ThenBy(b => b.Title)
            .ToListAsync(ct);

        return books.ConvertAll(b => new BookWithRelations(b, b.Authors.ToList(), b.Series));
    }

    /// <inheritdoc/>
    public async Task<bool> ExistsByNameAsync(
        string name, long? excludeCollectionId = null, CancellationToken ct = default) {
        var normalized = name.Trim().ToLower();

        return await Db.Set<Collection>()
            .Where(c => excludeCollectionId == null || c.CollectionId != excludeCollectionId)
            .AnyAsync(c => c.Name.ToLower() == normalized, ct);
    }
}
