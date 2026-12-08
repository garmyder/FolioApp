// src/Application/Authors/Commands/DeleteAuthor/DeleteAuthorsHandler.cs

using Folio.Application.Organizing;
using Folio.Core.Interfaces;
using MediatR;
using Serilog;

namespace Folio.Application.Authors.Commands.DeleteAuthor;

internal sealed class DeleteAuthorsHandler(IUnitOfWork uow, IBookFileService bookFileService, LibraryLayout layout)
    : IRequestHandler<DeleteAuthorsCommand, DeleteAuthorsResult> {
    public async Task<DeleteAuthorsResult> Handle(DeleteAuthorsCommand request, CancellationToken ct) {
        var authors = await uow.Authors.GetByIdsAsync(request.AuthorIds, ct);
        if (authors.Count == 0)
            return new DeleteAuthorsResult([], [], []);

        var idSet = authors.Select(a => a.AuthorId).ToHashSet();
        var books = await uow.Books.GetByAuthorIdsAsync(request.AuthorIds, ct);

        // Full removal only when EVERY author on the book is in the deletion set;
        // a mixed book just loses the batch authors and keeps the rest.
        var booksToDelete = books.Where(b => b.Authors.All(a => idSet.Contains(a.AuthorId))).ToList();
        var booksToDetach = books.Except(booksToDelete).ToList();

        foreach (var book in booksToDetach)
        foreach (var author in book.Authors.Where(a => idSet.Contains(a.AuthorId)).ToList())
            book.Authors.Remove(author);

        foreach (var book in booksToDelete)
            uow.Books.Delete(book);

        var filePaths = request.DeleteFiles
            ? booksToDelete.Select(b => b.FilePath).ToList()
            : (IReadOnlyList<string>)[];

        foreach (var author in authors)
            uow.Authors.Delete(author);

        Log.Logger.Information("Authors to delete: {Authors}", authors.Select(a => a.Name));
        Log.Logger.Information("Books to delete: {Books}", booksToDelete.Select(b => (b.BookId, b.Title, b.FilePath)));

        await uow.SaveChangesAsync(ct);

        // Best-effort — after the DB commit, so a filesystem failure never rolls back the deletion.
        foreach (var filePath in filePaths)
            await bookFileService.DeleteArchiveAsync(filePath, ct);

        // Prune the folders the deleted files left behind (e.g. the author's own folder).
        await bookFileService.PruneEmptyParentFoldersAsync(filePaths, layout.RootFolder, ct);

        return new DeleteAuthorsResult(
            idSet.ToList(),
            booksToDelete.Select(b => b.BookId).ToList(),
            booksToDetach.Select(b => b.BookId).ToList());
    }
}
