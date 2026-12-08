// src/Application/Collections/Queries/GetBooksInCollection/GetBooksInCollectionHandler.cs

using Folio.Application.Books;
using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Queries.GetBooksInCollection;

internal sealed class GetBooksInCollectionHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetBooksInCollectionQuery, IReadOnlyList<BookDto>> {
    public async Task<IReadOnlyList<BookDto>> Handle(GetBooksInCollectionQuery request, CancellationToken ct) {
        var books = await uow.Collections.GetBooksInCollectionAsync(request.CollectionId, ct);
        return books.Select(b => BookDtoMapper.ToDto(b, languageService)).ToList();
    }
}
