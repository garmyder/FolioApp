// src/Infrastructure/Services/BookFileMetadataService.cs

using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Infrastructure.Data;
using Folio.Infrastructure.Scanning.Writers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <inheritdoc cref="IBookFileMetadataService"/>
/// <remarks>
/// Assumes it runs within an already-scoped DbContext lifetime — callers that outlive
/// a single request (e.g. plugin facades) must resolve this from their own DI scope.
/// </remarks>
internal sealed class BookFileMetadataService(
    LibraryDbContext db,
    IBookScanner scanner,
    Fb2TitleInfoWriter titleInfoWriter,
    Fb2CoverWriter coverWriter,
    BookFileWriter fileWriter,
    IFileHasher hasher,
    ILogger<LookupCache> lookupLogger) : IBookFileMetadataService {
    public async Task<BookTitleMetadataDto> GetTitleMetadataAsync(long bookId, CancellationToken ct = default) {
        var book = await db.Books
                       .Include(b => b.Genres)
                       .Include(b => b.CoverInfo)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book {bookId} not found.");

        var metadata = await scanner.ParseFileAsync(book.FilePath, ct);

        return new BookTitleMetadataDto(
            metadata.Title,
            metadata.Authors.Select(a => new AuthorNameDto(a.FirstName, a.LastName, a.MiddleName)).ToList(),
            metadata.Genres.ToList(),
            metadata.Language,
            metadata.SeriesName,
            metadata.SeriesNumber,
            metadata.Date,
            metadata.Annotation);
    }

    public async Task UpdateTitleMetadataAsync(
        long bookId, BookTitleMetadataDto metadata, CancellationToken ct = default) {
        // Genres must be eagerly loaded — Book.UpdateGenres() clears/rebuilds the tracked
        // collection, and DbSet.FindAsync (used elsewhere) does not apply navigation includes,
        // which would otherwise make EF re-INSERT genre links that already exist in the DB.
        var book = await db.Books
                       .Include(b => b.Genres)
                       .Include(b => b.CoverInfo)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book {bookId} not found.");

        await using (var resolved = await scanner.ResolveFileAsync(book.FilePath, ct)) {
            var updatedBytes = await titleInfoWriter.BuildUpdatedDocumentAsync(resolved.Path, metadata, ct);
            await fileWriter.WriteAsync(book.FilePath, updatedBytes, ct);
        }

        await ResyncAfterFileWriteAsync(book, ct);
    }

    public async Task UpdateCoverAsync(
        long bookId, byte[] imageBytes, string mimeType, CancellationToken ct = default) {
        var book = await db.Books
                       .Include(b => b.Genres)
                       .Include(b => b.CoverInfo)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book {bookId} not found.");

        await using (var resolved = await scanner.ResolveFileAsync(book.FilePath, ct)) {
            var updatedBytes = await coverWriter.BuildUpdatedDocumentAsync(resolved.Path, imageBytes, mimeType, ct);
            await fileWriter.WriteAsync(book.FilePath, updatedBytes, ct);
        }

        await ResyncAfterFileWriteAsync(book, ct);
    }

    /// <summary>Re-hashes the file, re-parses fresh metadata, and syncs it back onto the Book entity.</summary>
    private async Task ResyncAfterFileWriteAsync(Book book, CancellationToken ct) {
        string fileHash;
        await using (var resolvedAfterWrite = await scanner.ResolveFileAsync(book.FilePath, ct))
            fileHash = await hasher.ComputeHashAsync(resolvedAfterWrite.Path, ct);

        var freshMetadata = await scanner.ParseFileAsync(book.FilePath, ct);

        var lookupCache = await LookupCache.CreateAsync(db, lookupLogger, ct);
        await BookMetadataSync.ApplyAsync(book, freshMetadata, fileHash, lookupCache, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task RenameAuthorInFileAsync(
        long bookId, AuthorNameDto oldName, AuthorNameDto newName, CancellationToken ct = default) {
        var book = await db.Books
                       .Include(b => b.Genres)
                       .Include(b => b.CoverInfo)
                       .FirstOrDefaultAsync(b => b.BookId == bookId, ct)
                   ?? throw new KeyNotFoundException($"Book {bookId} not found.");

        await using (var resolved = await scanner.ResolveFileAsync(book.FilePath, ct)) {
            var updatedBytes = await titleInfoWriter.BuildRenamedAuthorDocumentAsync(resolved.Path, oldName, newName, ct);
            await fileWriter.WriteAsync(book.FilePath, updatedBytes, ct);
        }

        await ResyncAfterFileWriteAsync(book, ct);
    }
}
