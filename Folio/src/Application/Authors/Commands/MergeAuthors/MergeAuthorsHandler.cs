// src/Application/Authors/Commands/MergeAuthors/MergeAuthorsHandler.cs

using System.IO;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Formats.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Folio.Application.Authors.Commands.MergeAuthors;

internal sealed class MergeAuthorsHandler(
    IUnitOfWork uow,
    IBookFileMetadataService fileMetadataService,
    IBookFileService fileService,
    ILogger<MergeAuthorsHandler> logger)
    : IRequestHandler<MergeAuthorsCommand, MergeAuthorsResult> {
    // Physical author sync is implemented for FB2 only.
    private static readonly FormatId Fb2 = FormatId.From(".fb2");

    public async Task<MergeAuthorsResult> Handle(MergeAuthorsCommand request, CancellationToken ct) {
        var merge = await uow.Authors.MergeAsync(request.SourceAuthorId, request.TargetAuthorId, ct);
        await uow.SaveChangesAsync(ct);

        // Physical file work is best-effort and runs after the DB merge is committed —
        // a failure for one book must not roll back the already-successful merge
        // (same reasoning as DeleteBooksHandler's physical file cleanup).
        // Order matters: metadata sync reads the file by its stored path, so it runs before the move.
        var syncFailed = 0;
        foreach (var impact in merge.AffectedBooks.Where(b => b.Format == Fb2)) {
            try {
                await SyncBookFileAsync(impact, merge.Source, merge.Target, ct);
            } catch (Exception ex) {
                syncFailed++;
                logger.LogWarning(ex,
                    "Failed to update author name in file for book {BookId} after merge", impact.BookId);
            }
        }

        var moveFailed = await RelocateBooksAsync(merge, ct);

        logger.LogInformation(
            "Author merge finished: {Moved} book(s), {SyncFailed} file sync failure(s), {MoveFailed} file move failure(s)",
            merge.AffectedBooks.Count, syncFailed, moveFailed);

        return new MergeAuthorsResult(merge.AffectedBooks.Count, syncFailed, moveFailed);
    }

    /// <summary>
    /// Moves every affected book into the target author's folder, keeping its sub-path
    /// relative to the source author's folder. Returns the number of books that could not be moved.
    /// </summary>
    private async Task<int> RelocateBooksAsync(AuthorMergeResult merge, CancellationToken ct) {
        var targetRoot = AuthorFolderPlanner.CommonFolder(merge.TargetOwnFilePaths);
        var sourceRoot = AuthorFolderPlanner.CommonFolder(merge.AffectedBooks.Select(b => b.FilePath));

        // Without any own book of the target its folder is unknown: files stay where they are.
        if (targetRoot is null || sourceRoot is null) {
            logger.LogInformation("Author folders could not be determined — book files were not moved");
            return 0;
        }

        var failed = 0;
        foreach (var impact in merge.AffectedBooks) {
            try {
                await RelocateBookAsync(impact.BookId, sourceRoot, targetRoot, ct);
            } catch (Exception ex) {
                failed++;
                logger.LogWarning(ex, "Failed to move file of book {BookId} after merge", impact.BookId);
            }
        }

        // Only empty folders are removed, so books that failed to move (and any foreign files) stay safe.
        await fileService.DeleteEmptyFolderTreeAsync(sourceRoot, ct);

        return failed;
    }

    private async Task RelocateBookAsync(long bookId, string sourceRoot, string targetRoot, CancellationToken ct) {
        var book = await uow.Books.GetByIdAsync(bookId, ct)
                   ?? throw new InvalidOperationException($"Book {bookId} not found.");

        var oldPath = book.FilePath;
        var targetFolder = AuthorFolderPlanner.ResolveTargetFolder(sourceRoot, targetRoot, oldPath);
        var newPath = await fileService.MoveToFolderAsync(oldPath, targetFolder, ct);
        if (newPath == oldPath) return;

        book.FilePath = newPath;
        try {
            await uow.SaveChangesAsync(ct);
        } catch {
            // The DB still points at the old location: put the file back so the book is not lost.
            book.FilePath = oldPath;
            try {
                var oldFolder = Path.GetDirectoryName(ArchiveEntryPath.Parse(oldPath).ArchivePath)!;
                await fileService.MoveToFolderAsync(newPath, oldFolder, CancellationToken.None);
            } catch (Exception rollbackEx) {
                logger.LogError(rollbackEx, "Could not restore '{NewPath}' to its old location", newPath);
            }
            throw;
        }
    }

    /// <summary>
    /// Replaces the source author's &lt;author&gt; entry with the target's name in the book's
    /// physical file. If the book already had the target as a separate co-author entry,
    /// the source's entry is removed instead of rewritten, to avoid a duplicate author tag.
    /// </summary>
    private async Task SyncBookFileAsync(
        AuthorMergeBookImpact impact, AuthorNameSnapshot source, AuthorNameSnapshot target, CancellationToken ct) {
        var metadata = await fileMetadataService.GetTitleMetadataAsync(impact.BookId, ct);
        var authors = metadata.Authors.ToList();

        var matchIndex = authors.FindIndex(a => NamesEqual(a, source));
        if (matchIndex < 0) return; // File already drifted from the DB — nothing to fix here.

        if (impact.TargetAlreadyPresent)
            authors.RemoveAt(matchIndex);
        else
            authors[matchIndex] = new AuthorNameDto(target.FirstName, target.LastName, target.MiddleName);

        await fileMetadataService.UpdateTitleMetadataAsync(
            impact.BookId, metadata with { Authors = authors }, ct);
    }

    private static bool NamesEqual(AuthorNameDto a, AuthorNameSnapshot s) =>
        string.Equals(Normalize(a.FirstName), Normalize(s.FirstName), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Normalize(a.LastName), Normalize(s.LastName), StringComparison.OrdinalIgnoreCase);
    // string.Equals(Normalize(a.MiddleName), Normalize(s.MiddleName), StringComparison.OrdinalIgnoreCase);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
