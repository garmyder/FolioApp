// src/Plugins/BookCatalogApi.cs

using Folio.Application.Authors.Queries.GetAllAuthors;
using Folio.Application.Books.Queries.FindExistingBooks;
using Folio.Application.Books.Queries.GetAllBooks;
using Folio.Application.Books.Queries.GetBooksByAuthor;
using Folio.Application.Books.Queries.GetBooksByIds;
using Folio.Application.Genres.Queries.GetAllGenres;
using Folio.Application.Languages.Queries.GetContentLanguages;
using Folio.Contracts.DTOs;
using Folio.PluginApi;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

/// <summary>
/// Read-only catalog facade backed by existing Application-layer queries.
/// Each call creates its own DI scope so the underlying scoped DbContext/IUnitOfWork
/// is not held open for the plugin's entire lifetime.
/// </summary>
public sealed class BookCatalogApi(IServiceScopeFactory scopeFactory) : IBookCatalogApi {
    public Task<IReadOnlyList<BookDto>> GetBooksByIdsAsync(IReadOnlyList<long> bookIds, CancellationToken ct = default) =>
        SendAsync(new GetBooksByIdsQuery(bookIds), ct);

    public Task<IReadOnlyList<BookDto>> GetBooksAsync(CancellationToken ct = default) =>
        SendAsync(new GetAllBooksQuery(), ct);

    public Task<BookDto?> GetBookAsync(long bookId, CancellationToken ct = default) =>
        throw new NotImplementedException("Not needed by any plugin yet.");

    public Task<IReadOnlyList<BookDto>> GetBooksByAuthorAsync(long authorId, CancellationToken ct = default) =>
        SendAsync(new GetBooksByAuthorQuery(authorId), ct);

    public Task<IReadOnlyList<AuthorDto>> GetAuthorsAsync(CancellationToken ct = default) =>
        SendAsync(new GetAllAuthorsQuery(), ct);

    public Task<IReadOnlyList<GenreDto>> GetGenresAsync(CancellationToken ct = default) =>
        SendAsync(new GetAllGenresQuery(), ct);

    public Task<IReadOnlyList<LanguageDto>> GetLanguagesAsync(CancellationToken ct = default) =>
        SendAsync(new GetContentLanguagesQuery(), ct);

    public Task<IReadOnlyList<bool>> FindExistingBooksAsync(IReadOnlyList<BookKey> keys, CancellationToken ct = default) =>
        SendAsync(new FindExistingBooksQuery(keys), ct);

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken ct) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }
}
