// src/Infrastructure/Services/BookMetadataSync.cs

using Folio.Core.Domain;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Applies parsed file metadata onto an existing Book entity: title/annotation/published/
/// series/language/genres and file hash. Used by both directory import (update branch)
/// and single-book resync after a plugin writes to the physical file.
/// Does not touch Book.Authors — author identity changes are handled separately
/// via a direct, id-based rename to avoid name-resolution ambiguity.
/// </summary>
internal static class BookMetadataSync {
    public static async Task ApplyAsync(
        Book book, BookMetadata meta, string fileHash, LookupCache lookupCache, CancellationToken ct) {
        var languageId = await lookupCache.GetOrCreateLanguageIdAsync(meta.Language, ct);
        var seriesId = await lookupCache.GetOrCreateSeriesIdAsync(meta.SeriesName, ct);

        book.UpdateFromScan(
            meta.Title, meta.Annotation, meta.Published, fileHash, seriesId, meta.SeriesNumber, languageId);

        var genres = await lookupCache.GetGenresAsync(meta.Genres, ct);
        book.UpdateGenres(genres);

        book.CoverInfo.UpdateCover(meta.CoverBytes);
    }
}
