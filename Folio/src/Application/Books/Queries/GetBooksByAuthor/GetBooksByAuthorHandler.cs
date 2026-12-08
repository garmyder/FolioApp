// src/Application/Books/Queries/GetBooksByAuthor/GetBooksByAuthorHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetBooksByAuthor;

internal sealed class GetBooksByAuthorHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetBooksByAuthorQuery, IReadOnlyList<BookDto>> {
    public async Task<IReadOnlyList<BookDto>> Handle(
        GetBooksByAuthorQuery request, CancellationToken ct) {
        var books = await uow.Books.GetByAuthorAsync(request.AuthorId, ct);
        return [.. books.Select(b => BookDtoMapper.ToDto(b, languageService))];
    }
}
