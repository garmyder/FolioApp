// src/Application/Books/Queries/GetFilteredBooks/GetFilteredBooksHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Queries.GetFilteredBooks;

internal sealed class GetFilteredBooksHandler(IUnitOfWork uow, IAppLanguageService languageService)
    : IRequestHandler<GetFilteredBooksQuery, IReadOnlyList<BookDto>> {
    private const string UnratedCode = "Unrated";

    public async Task<IReadOnlyList<BookDto>> Handle(
        GetFilteredBooksQuery request, CancellationToken ct) {
        var books = await uow.Books.GetFilteredAsync(
            request.Languages, request.Genres, request.IncludeSubgenres, request.AuthorIds, ct);

        // Reading status filter (AND condition)
        if (!string.IsNullOrEmpty(request.ReadingStatus)) {
            var targetRead = request.ReadingStatus.Equals("Read", StringComparison.OrdinalIgnoreCase);
            books = books.Where(bwr => bwr.Book.Read == targetRead).ToList();
        }

        // Rating filter (AND condition); null and legacy 0 both mean "unrated"
        if (request.RatingCode is { Length: > 0 } code) {
            if (code.Equals(UnratedCode, StringComparison.OrdinalIgnoreCase))
                books = books.Where(bwr => bwr.Book.Rate is null or 0).ToList();
            else if (Enum.TryParse<BookRating>(code, ignoreCase: true, out var target) && Enum.IsDefined(target))
                books = books.Where(bwr => bwr.Book.Rate == target).ToList();
        }

        return [.. books.Select(b => BookDtoMapper.ToDto(b, languageService))];
    }
}
