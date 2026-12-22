// src/Application/Books/BookDtoMapper.cs

using Folio.Contracts;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces;

namespace Folio.Application.Books;

/// <summary>
/// Shared mapping from the domain's BookWithRelations projection to the Contracts-layer
/// BookDto, used by every query that returns books so the mapping stays in one place.
/// </summary>
internal static class BookDtoMapper {
    public static BookDto ToDto(BookWithRelations bwr, IAppLanguageService languageService) {
        // Names are resolved once and reused for both the display string and the genre links.
        var genres = bwr.Book.Genres
            .Select(bg => new GenreRefDto(bg.Genre.Code, bg.Genre.GetName(languageService.CurrentLanguage)))
            .ToList();

        return new BookDto(
            bwr.Book.BookId,
            bwr.Book.Title,
            // The plugin API still speaks the closed BookFormat enum; unknown codes map to Unknown.
            BookFormatExtensions.FromString(bwr.Book.Format.Code),
            genres.Count > 0 ? string.Join(", ", genres.Select(g => g.Name)) : null,
            bwr.Book.Language?.Code,
            bwr.Series?.SeriesName,
            bwr.Book.SeriesNumber,
            bwr.Book.Read,
            bwr.Book.Rate,
            bwr.Book.Annotation,
            bwr.Book.CoverInfo?.Cover,
            string.Join(", ", bwr.Authors.Select(a => a.Name)),
            bwr.Authors.Select(a => a.AuthorId).ToList(),
            bwr.Book.BookCollections.Select(bc => new CollectionMenuItemDto(bc.CollectionId, bc.Collection.Name)).ToList(),
            genres,
            // The physical file on disk: the archive itself for zipped books.
            ArchiveEntryPath.Parse(bwr.Book.FilePath).ArchivePath);
    }
}
