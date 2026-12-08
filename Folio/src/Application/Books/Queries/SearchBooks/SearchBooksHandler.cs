// src/Application/Books/Queries/SearchBooks/SearchBooksHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.SearchBooks;

internal sealed class SearchBooksHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<SearchBooksQuery, IReadOnlyList<BookDto>> {
    public async Task<IReadOnlyList<BookDto>> Handle(
        SearchBooksQuery request, CancellationToken ct) {
        if (string.IsNullOrWhiteSpace(request.SearchTerm))
            return [];

        var books = await uow.Books.SearchAsync(request.SearchTerm, ct);
        return books.Select(b => BookDtoMapper.ToDto(b, languageService)).ToList();
    }
}
