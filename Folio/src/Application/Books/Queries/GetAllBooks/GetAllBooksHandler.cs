// src/Application/Books/Queries/GetAllBooks/GetAllBooksHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetAllBooks;

internal sealed class GetAllBooksHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetAllBooksQuery, IReadOnlyList<BookDto>> {
    public async Task<IReadOnlyList<BookDto>> Handle(GetAllBooksQuery request, CancellationToken ct) {
        var books = await uow.Books.GetAllWithRelationsAsync(ct);
        return [.. books.Select(b => BookDtoMapper.ToDto(b, languageService))];
    }
}
