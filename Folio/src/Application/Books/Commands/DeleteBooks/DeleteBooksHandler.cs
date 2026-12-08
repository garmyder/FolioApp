// src/Application/Books/Commands/DeleteBooks/DeleteBooksHandler.cs

using Folio.Application.Organizing;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Books.Commands.DeleteBooks;

internal sealed class DeleteBooksHandler(IUnitOfWork uow, IBookFileService bookFileService, LibraryLayout layout)
    : IRequestHandler<DeleteBooksCommand, DeleteBooksResult> {
    public async Task<DeleteBooksResult> Handle(DeleteBooksCommand request, CancellationToken ct) {
        // 1. Load books with their authors BEFORE deletion.
        //    ExecuteDeleteAsync bypasses EF change tracking, so author associations
        //    must be captured up front to detect orphaned authors afterward.
        var books = await uow.Books.GetByIdsWithAuthorsAsync(request.BookIds, ct);

        var authorIds = books
            .SelectMany(b => b.Authors)
            .Select(a => a.AuthorId)
            .Distinct()
            .ToList();

        var filePaths = request.DeleteFiles
            ? books.Select(b => b.FilePath).ToList()
            : (IReadOnlyList<string>)[];

        // 2. Delete books from the database.
        await uow.Books.DeleteRangeAsync(request.BookIds, ct);

        // 3. Remove authors that now have zero books to maintain referential integrity.
        var deletedAuthorIds = await uow.Authors.DeleteOrphanedAsync(authorIds, ct);

        // 4. Best-effort physical archive cleanup — runs after DB changes are committed
        // so a filesystem failure can never roll back an already-successful deletion.
        foreach (var filePath in filePaths)
            await bookFileService.DeleteArchiveAsync(filePath, ct);

        // 5. Prune the folders the deleted files left behind (e.g. an author folder without books).
        await bookFileService.PruneEmptyParentFoldersAsync(filePaths, layout.RootFolder, ct);

        return new DeleteBooksResult(request.BookIds.Count, deletedAuthorIds);
    }
}
