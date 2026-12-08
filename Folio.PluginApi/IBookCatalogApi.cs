// Folio.PluginApi/IBookCatalogApi.cs

using Folio.Contracts.DTOs;

namespace Folio.PluginApi;

/// <summary>
/// Read-only access to catalog reference data.
/// Reuses existing Contracts-layer DTOs directly (no plugin-specific projection),
/// since the plugin ecosystem is closed-source and trusted.
/// </summary>
public interface IBookCatalogApi {
    Task<IReadOnlyList<BookDto>> GetBooksAsync(CancellationToken ct = default);
    Task<BookDto?> GetBookAsync(long bookId, CancellationToken ct = default);
    Task<IReadOnlyList<BookDto>> GetBooksByAuthorAsync(long authorId, CancellationToken ct = default);
    Task<IReadOnlyList<BookDto>> GetBooksByIdsAsync(IReadOnlyList<long> bookIds, CancellationToken ct = default);
    Task<IReadOnlyList<AuthorDto>> GetAuthorsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<GenreDto>> GetGenresAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LanguageDto>> GetLanguagesAsync(CancellationToken ct = default);

    /// <summary>
    /// Tells for each key whether the library already has a book with that title by that author. A light query
    /// (no covers): the answer is a hint, since names and titles are compared in a normalized form.
    /// The result has one flag per key, in the order of the keys.
    /// </summary>
    Task<IReadOnlyList<bool>> FindExistingBooksAsync(IReadOnlyList<BookKey> keys, CancellationToken ct = default);
}