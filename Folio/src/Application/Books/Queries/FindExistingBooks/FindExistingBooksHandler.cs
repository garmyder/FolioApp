// src/Application/Books/Queries/FindExistingBooks/FindExistingBooksHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.FindExistingBooks;

/// <summary>
/// Answers <see cref="FindExistingBooksQuery"/> with two light queries instead of loading books with covers:
/// the list of author names (matched in memory), then the titles of the books of the authors that matched.
/// </summary>
internal sealed class FindExistingBooksHandler(IUnitOfWork uow)
    : IRequestHandler<FindExistingBooksQuery, IReadOnlyList<bool>> {
    public async Task<IReadOnlyList<bool>> Handle(FindExistingBooksQuery request, CancellationToken ct) {
        var keys = request.Keys;
        if (keys.Count == 0)
            return [];

        // 1. Which library authors are the authors of each key?
        var authors = BookMatcher.IndexAuthors(await uow.Books.GetAuthorNamesAsync(ct));
        var authorIdsByKey = keys.Select(key => BookMatcher.FindAuthorIds(authors, key.Authors)).ToList();

        var candidateIds = authorIdsByKey.SelectMany(ids => ids).Distinct().ToList();
        if (candidateIds.Count == 0)
            return [.. keys.Select(_ => false)];

        // 2. The titles of those authors' books, then one flag per key.
        var titlesByAuthor = BookMatcher.IndexTitles(await uow.Books.GetTitlesByAuthorIdsAsync(candidateIds, ct));

        return [.. keys.Select((key, i) => BookMatcher.HasBook(titlesByAuthor, authorIdsByKey[i], key.Title))];
    }
}
