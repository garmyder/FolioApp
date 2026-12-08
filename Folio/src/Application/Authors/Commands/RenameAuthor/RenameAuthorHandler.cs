// src/Application/Authors/Commands/RenameAuthor/RenameAuthorHandler.cs

using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Folio.Application.Authors.Commands.RenameAuthor;

/// <summary>
/// Renames an author in the database, then updates the matching &lt;author&gt; entry in
/// every one of their book files on a best-effort basis. Co-authored books are updated
/// too — only the entry matching the author's old first + last name is touched, co-authors
/// are left untouched. Per-book file failures are logged and do not roll back the DB rename
/// or block the remaining books.
/// </summary>
internal sealed class RenameAuthorHandler(
    IUnitOfWork unitOfWork,
    IBookFileMetadataService fileMetadataService,
    ILogger<RenameAuthorHandler> logger) : IRequestHandler<RenameAuthorCommand, AuthorRenameResult> {
    public async Task<AuthorRenameResult> Handle(RenameAuthorCommand request, CancellationToken ct) {
        var author = await unitOfWork.Authors.GetWithBooksAsync(request.AuthorId, ct)
                     ?? throw new KeyNotFoundException($"Author {request.AuthorId} not found.");

        // Captured before the rename — this is the key used to locate the matching
        // <author> entry inside each book file (middle name is not used for matching).
        var oldName = new AuthorNameDto(author.FirstName, author.LastName, author.MiddleName);
        var newName = new AuthorNameDto(request.NewFirstName, request.NewLastName, request.NewMiddleName);

        author.Rename(request.NewFirstName, request.NewLastName, request.NewMiddleName);
        await unitOfWork.SaveChangesAsync(ct);

        var bookIds = author.Books.Select(b => b.BookId).ToList();
        var failedCount = 0;

        for (var i = 0; i < bookIds.Count; i++) {
            try {
                await fileMetadataService.RenameAuthorInFileAsync(bookIds[i], oldName, newName, ct);
            } catch (Exception ex) {
                failedCount++;
                logger.LogError(ex,
                    "Failed to rename author in file for book {BookId} during author {AuthorId} rename.",
                    bookIds[i], request.AuthorId);
            }

            request.Progress?.Report(new AuthorRenameProgress(i + 1, bookIds.Count));
        }

        return new AuthorRenameResult(bookIds.Count, failedCount);
    }
}
