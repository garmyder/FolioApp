// src/Core/Interfaces/Repositories/IBookRepository.cs

using Folio.Application.Books.Queries.GetFilterOptions;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;

namespace Folio.Core.Interfaces.Repositories;

public interface IBookRepository : IRepository<Book> {
    Task<IReadOnlyList<BookWithRelations>> GetByAuthorAsync(long authorId, CancellationToken ct = default);
    Task<IReadOnlyList<BookWithRelations>> SearchAsync(string query, CancellationToken ct = default);
    Task<IReadOnlyList<Book>> GetByIdsAsync(IReadOnlyList<long> ids, CancellationToken ct = default);

    /// <summary>
    /// Returns books by ids with full relations loaded (authors, series, genres, language, collections).
    /// Used to refresh already-displayed rows after an out-of-band change (e.g. a plugin edit).
    /// </summary>
    Task<IReadOnlyList<BookWithRelations>> GetByIdsWithRelationsAsync(
        IReadOnlyList<long> ids, CancellationToken ct = default);

    /// <summary>
    /// Returns every book in the library with full relations loaded (authors, series, genres, language, collections).
    /// </summary>
    Task<IReadOnlyList<BookWithRelations>> GetAllWithRelationsAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns books by their IDs with the <see cref="Book.Authors"/> navigation loaded.
    /// Use this before bulk deletion to capture which authors may become orphaned.
    /// </summary>
    Task<IReadOnlyList<Book>> GetByIdsWithAuthorsAsync(IReadOnlyList<long> ids, CancellationToken ct = default);

    Task DeleteRangeAsync(IReadOnlyList<long> ids, CancellationToken ct = default);

    Task<IReadOnlyList<BookWithRelations>> GetFilteredAsync(
        IReadOnlyList<string> languages,
        IReadOnlyList<string> genres,
        bool matchAll,
        IReadOnlyList<long>? authorIds = null, // authorIds: null means the whole library, an empty list matches no books.
        CancellationToken ct = default);

    Task<IReadOnlyList<LanguageDto>> GetAllLanguagesAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default);

    Task<IReadOnlyList<GenreDto>> GetAllGenresAsync(
        string languageCode, IReadOnlyList<long>? authorIds = null, CancellationToken ct = default);


    /// <summary>Computes read/unread counts directly in the database.</summary>
    Task<ReadingCountersDto> GetReadingCountersAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default);

    /// <summary>
    /// Computes per-rating counts directly in the database (no relation loading).
    /// </summary>
    Task<RatingCountersDto> GetRatingCountersAsync(
        IReadOnlyList<long>? authorIds = null, CancellationToken ct = default);

    /// <summary>
    /// Adds a single book to a collection.
    /// </summary>
    Task AddBookToCollectionAsync(long bookId, long collectionId, CancellationToken ct = default);

    /// <summary>
    /// Removes a single book from a collection.
    /// </summary>
    Task RemoveBookFromCollectionAsync(long bookId, long collectionId, CancellationToken ct = default);

    /// <summary>
    /// Adds multiple books to a collection in a single batch. Books already linked are skipped.
    /// </summary>
    Task AddBooksToCollectionAsync(IReadOnlyList<long> bookIds, long collectionId, CancellationToken ct = default);

    /// <summary>
    /// Removes multiple books from a collection in a single batch.
    /// </summary>
    Task RemoveBooksFromCollectionAsync(IReadOnlyList<long> bookIds, long collectionId, CancellationToken ct = default);

    /// <summary>
    /// Retrieves the IDs of all collections that a specific book belongs to.
    /// </summary>
    Task<IReadOnlyList<long>> GetBookCollectionIdsAsync(long bookId, CancellationToken ct = default);

    /// <summary>
    /// Returns the total number of unique books in the library.
    /// Unlike summing per-author book counts, this correctly handles
    /// books with multiple authors by counting each book only once.
    /// </summary>
    Task<int> GetTotalCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns every book that has at least one of the given authors, with Authors loaded.
    /// </summary>
    Task<IReadOnlyList<Book>> GetByAuthorIdsAsync(IReadOnlyList<long> authorIds, CancellationToken ct = default);

    /// <summary>
    /// Returns only the cover image bytes for a single book. Thanks to table splitting,
    /// this reads a single column from the "Books" row — no other Book data is fetched.
    /// </summary>
    Task<byte[]?> GetCoverAsync(long bookId, CancellationToken ct = default);

    /// <summary>
    /// Returns untracked books by ids with only what file naming needs loaded: authors, series
    /// and language (no genres, collections or cover).
    /// </summary>
    Task<IReadOnlyList<Book>> GetByIdsForNamingAsync(IReadOnlyList<long> ids, CancellationToken ct = default);

    /// <summary>
    /// Id and name parts of every author, without books or counters: a light list that is matched in memory
    /// (SQLite cannot compare Cyrillic case-insensitively).
    /// </summary>
    Task<IReadOnlyList<AuthorNameRow>> GetAuthorNamesAsync(CancellationToken ct = default);

    /// <summary>
    /// The title of every book written by any of the given authors, with the ids of all the book's authors.
    /// No covers or annotations are loaded.
    /// </summary>
    Task<IReadOnlyList<BookTitleRow>> GetTitlesByAuthorIdsAsync(
        IReadOnlyList<long> authorIds, CancellationToken ct = default);
}
