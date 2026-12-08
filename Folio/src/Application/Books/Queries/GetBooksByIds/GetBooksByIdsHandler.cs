// src/Application/Books/Queries/GetBooksByIds/GetBooksByIdsHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetBooksByIds;

internal sealed class GetBooksByIdsHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetBooksByIdsQuery, IReadOnlyList<BookDto>> {
    public async Task<IReadOnlyList<BookDto>> Handle(GetBooksByIdsQuery request, CancellationToken ct) {
        var books = await uow.Books.GetByIdsWithRelationsAsync(request.BookIds, ct);
        return [.. books.Select(b => BookDtoMapper.ToDto(b, languageService))];
    }
}
