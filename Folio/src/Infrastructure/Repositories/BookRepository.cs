// src/Infrastructure/Repositories/BookRepository.cs

using Folio.Application.Books.Queries.GetFilterOptions;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces.Repositories;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Repositories;

internal sealed class BookRepository(LibraryDbContext db)
    : EfRepository<Book>(db), IBookRepository {
    /// <summary>Base query with all navigation properties loaded.</summary>
    private IQueryable<Book> WithRelations => Db.Books
        .AsSplitQuery()
        .Include(b => b.Authors)
        .Include(b => b.Series)
        .Include(b => b.Genres)
        .ThenInclude(bg => bg.Genre)
        .ThenInclude(g => g.Translations)
        .Include(b => b.Language)
        .Include(b => b.BookCollections)
        .ThenInclude(bc => bc.Collection);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> GetByAuthorAsync(
        long authorId, CancellationToken ct = default) {
        var books = await WithRelations
            .Where(b => b.Authors.Any(a => a.AuthorId == authorId))
            .OrderBy(b => b.SeriesId)
            .ThenBy(b => b.SeriesNumber)
            .ThenBy(b => b.Title)
            .ToListAsync(ct);

        return books.ConvertAll(ToRelations);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> SearchAsync(
        string query, CancellationToken ct = default) {
        var q = query.Trim();

        var books = await WithRelations
            .Where(b => EF.Functions.Like(b.Title, $"%{q}%") ||
                        b.Authors.Any(a =>
                            EF.Functions.Like(a.LastName, $"%{q}%") ||
                            EF.Functions.Like(a.FirstName, $"%{q}%")))
            .OrderBy(b => b.Title)
            .ToListAsync(ct);

        return books.ConvertAll(ToRelations);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> GetFilteredAsync(
        IReadOnlyList<string> languages,
        IReadOnlyList<string> genres,
        bool matchAll,
        IReadOnlyList<long>? authorIds = null,
        CancellationToken ct = default) {

        var query = InScope(WithRelations.AsNoTracking(), authorIds);

        // 1. Filter by language codes if any are selected
        if (languages is { Count: > 0 })
            query = query.Where(b => b.Language != null && languages.Contains(b.Language.Code));

        // 2. Filter by genre codes using many-to-many logic
        if (genres is { Count: > 0 }) {
            query = matchAll
                // Match ALL: book must contain every selected genre code
                ? query.Where(b => genres.All(code => b.Genres.Any(bg => bg.Genre.Code == code)))
                // Match ANY: book must contain at least one selected genre code
                : query.Where(b => b.Genres.Any(bg => genres.Contains(bg.Genre.Code)));
        }

        var books = await query
            .OrderBy(b => b.SeriesId)
            .ThenBy(b => b.SeriesNumber)
            .ThenBy(b => b.Title)
            .ToListAsync(ct);

        return books.ConvertAll(ToRelations);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Book>> GetByIdsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) =>
        await Db.Books
            .Where(b => ids.Contains(b.BookId))
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> GetByIdsWithRelationsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) {
        var books = await WithRelations
            .Include(b => b.CoverInfo)
            .Where(b => ids.Contains(b.BookId))
            .ToListAsync(ct);

        return books.ConvertAll(ToRelations);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookWithRelations>> GetAllWithRelationsAsync(CancellationToken ct = default) {
        var books = await WithRelations
            .Include(b => b.CoverInfo)
            .ToListAsync(ct);

        return books.ConvertAll(ToRelations);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Book>> GetByIdsWithAuthorsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) =>
        await Db.Books
            .Include(b => b.Authors)
            .Where(b => ids.Contains(b.BookId))
            .ToListAsync(ct);

    /// <inheritdoc/>
    /// <remarks>
    /// Deletes through tracked entities: ExecuteDelete is not supported for the Books table because
    /// it holds data for more than one entity type. Commits immediately, like the former bulk delete,
    /// so callers can rely on the rows being gone (e.g. for orphaned-author cleanup).
    /// </remarks>
    public async Task DeleteRangeAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) {
        var books = await GetByIdsAsync(ids, ct);
        Db.Books.RemoveRange(books);
        await Db.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<LanguageDto>> GetAllLanguagesAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default) {
        var counts = await InScope(Db.Books, authorIds)
            .Where(b => b.Language != null)
            .GroupBy(b => b.Language!.Code)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Code, x => x.Count, ct);

        // All languages are returned, including those without books in scope.
        var languages = await Db.Set<Language>()
            .Select(l => new { l.Code, l.Name })
            .ToListAsync(ct);

        return languages
            .Select(l => new LanguageDto(l.Code, l.Name, counts.GetValueOrDefault(l.Code)))
            .OrderBy(l => l.DisplayName)
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<GenreDto>> GetAllGenresAsync(
        string languageCode, IReadOnlyList<long>? authorIds = null, CancellationToken ct = default) {
        var bookCounts = await InScope(Db.Books, authorIds)
            .SelectMany(b => b.Genres)
            .GroupBy(bg => bg.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count, ct);

        var genres = await Db.Genres
            .Select(g => new {
                g.GenreId,
                g.Code,
                g.ParentId,
                g.Status,
                DisplayName = g.Translations
                                  .Where(t => t.LanguageCode == languageCode)
                                  .Select(t => t.Name)
                                  .FirstOrDefault()
                              ?? g.Translations
                                  .Where(t => t.LanguageCode == "en")
                                  .Select(t => t.Name)
                                  .FirstOrDefault()
                              ?? g.Code
            })
            .OrderBy(x => x.DisplayName)
            .ToListAsync(ct);

        return genres
            .Select(x => new GenreDto(
                x.GenreId, x.Code, x.DisplayName, x.ParentId, x.Status,
                bookCounts.GetValueOrDefault(x.GenreId, 0)))
            .ToList();
    }

    /// <inheritdoc/>
    public async Task<ReadingCountersDto> GetReadingCountersAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default) {
        var books = InScope(Db.Books, authorIds);
        var readCount = await books.CountAsync(b => b.Read, ct);
        var totalCount = await books.CountAsync(ct);
        return new ReadingCountersDto(readCount, totalCount - readCount);
    }

    /// <inheritdoc/>
    public async Task<RatingCountersDto> GetRatingCountersAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default) {
        // Unrated books (null) are grouped under key 0; the key is non-nullable
        // as required by ToDictionaryAsync's notnull constraint.
        var counts = await InScope(Db.Books, authorIds)
            .GroupBy(b => (int)(b.Rate ?? 0))
            .Select(g => new { Rate = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Rate, x => x.Count, ct);

        int CountFor(BookRating? rating) => counts.GetValueOrDefault((int)(rating ?? 0), 0);

        return new RatingCountersDto(
            CountFor(BookRating.Poor), CountFor(BookRating.Bland), CountFor(BookRating.Readable),
            CountFor(BookRating.Interesting), CountFor(BookRating.Excellent),
            CountFor(null));
    }

    /// <inheritdoc/>
    /// <exception cref="KeyNotFoundException">Thrown when the book with the specified id does not exist.</exception>
    public async Task AddBookToCollectionAsync(long bookId, long collectionId, CancellationToken ct = default) {
        var book = await Db.Books
                       .Include(b => b.BookCollections)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book with ID {bookId} was not found.");

        book.AddToCollection(collectionId);
    }

    /// <inheritdoc/>
    /// <exception cref="KeyNotFoundException">Thrown when the book with the specified id does not exist.</exception>
    public async Task RemoveBookFromCollectionAsync(long bookId, long collectionId, CancellationToken ct = default) {
        var book = await Db.Books
                       .Include(b => b.BookCollections)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book with ID {bookId} was not found.");

        book.RemoveFromCollection(collectionId);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Bypasses the <see cref="Book"/> aggregate intentionally: loading every book just to
    /// call <see cref="Book.AddToCollection"/> would be wasteful for bulk operations.
    /// Existing links are filtered out first to avoid PK violations.
    /// </remarks>
    public async Task AddBooksToCollectionAsync(
        IReadOnlyList<long> bookIds, long collectionId, CancellationToken ct = default) {
        if (bookIds.Count == 0) return;

        var alreadyLinked = await Db.Set<BookCollection>()
            .Where(bc => bc.CollectionId == collectionId && bookIds.Contains(bc.BookId))
            .Select(bc => bc.BookId)
            .ToListAsync(ct);

        var newLinks = bookIds
            .Except(alreadyLinked)
            .Select(bookId => new BookCollection(bookId, collectionId));

        await Db.Set<BookCollection>().AddRangeAsync(newLinks, ct);
    }

    /// <inheritdoc/>
    public async Task RemoveBooksFromCollectionAsync(
        IReadOnlyList<long> bookIds, long collectionId, CancellationToken ct = default) {
        if (bookIds.Count == 0) return;

        await Db.Set<BookCollection>()
            .Where(bc => bc.CollectionId == collectionId && bookIds.Contains(bc.BookId))
            .ExecuteDeleteAsync(ct);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<long>> GetBookCollectionIdsAsync(long bookId, CancellationToken ct = default) =>
        await Db.Set<BookCollection>()
            .AsNoTracking()
            .Where(bc => bc.BookId == bookId)
            .Select(bc => bc.CollectionId)
            .ToListAsync(ct);

    private static BookWithRelations ToRelations(Book b)
        => new(b, b.Authors.ToList(), b.Series);

    /// <inheritdoc/>
    public Task<int> GetTotalCountAsync(CancellationToken ct = default) =>
        Db.Books.CountAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Book>> GetByAuthorIdsAsync(
        IReadOnlyList<long> authorIds, CancellationToken ct = default) =>
        await Db.Books
            .Include(b => b.Authors)
            .Where(b => b.Authors.Any(a => authorIds.Contains(a.AuthorId)))
            .ToListAsync(ct);

    /// <inheritdoc/>
    public Task<byte[]?> GetCoverAsync(long bookId, CancellationToken ct = default) =>
        Db.Books
            .Where(b => b.BookId == bookId)
            .Select(b => b.CoverInfo.Cover)
            .FirstOrDefaultAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<AuthorNameRow>> GetAuthorNamesAsync(CancellationToken ct = default) =>
        await Db.Authors
            .AsNoTracking()
            .Select(a => new AuthorNameRow(a.AuthorId, a.FirstName, a.LastName, a.MiddleName))
            .ToListAsync(ct);

    /// <inheritdoc/>
    public async Task<IReadOnlyList<BookTitleRow>> GetTitlesByAuthorIdsAsync(
        IReadOnlyList<long> authorIds, CancellationToken ct = default) {
        if (authorIds.Count == 0)
            return [];

        // Titles and author ids only: no covers, annotations or navigation graphs are loaded.
        var rows = await Db.Books
            .AsNoTracking()
            .Where(b => b.Authors.Any(a => authorIds.Contains(a.AuthorId)))
            .Select(b => new { b.Title, AuthorIds = b.Authors.Select(a => a.AuthorId).ToList() })
            .ToListAsync(ct);

        return rows.ConvertAll(r => new BookTitleRow(r.Title, r.AuthorIds));
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<Book>> GetByIdsForNamingAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default) =>
        await Db.Books
            .AsNoTracking()
            .Include(b => b.Authors)
            .Include(b => b.Series)
            .Include(b => b.Language)
            .Where(b => ids.Contains(b.BookId))
            .ToListAsync(ct);

    /// <summary>Limits books to the given authors; <c>null</c> leaves the query unchanged.</summary>
    private static IQueryable<Book> InScope(IQueryable<Book> books, IReadOnlyList<long>? authorIds) =>
        authorIds is null
            ? books
            : books.Where(b => b.Authors.Any(a => authorIds.Contains(a.AuthorId)));
}
