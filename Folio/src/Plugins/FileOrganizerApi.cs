// src/Plugins/FileOrganizerApi.cs

using System.IO;
using CommunityToolkit.Mvvm.Messaging;
using Folio.Application.Books.Commands.DeleteBooks;
using Folio.Application.Organizing;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Core.IO;
using Folio.PluginApi;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

/// <summary>
/// File system facade backed by IUnitOfWork/IBookScanner/IBookFileService.
/// Each call creates its own DI scope, consistent with the other plugin API facades.
/// </summary>
public sealed class FileOrganizerApi(IServiceScopeFactory scopeFactory) : IFileOrganizerApi {
    public async Task<string> GetBookFilePathAsync(long bookId, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var layout = scope.ServiceProvider.GetRequiredService<LibraryLayout>();

        var book = await uow.Books.GetByIdAsync(bookId, ct)
                   ?? throw new PluginOperationException($"Book {bookId} not found.");

        try {
            return layout.GetLogicalPath(book.FilePath);
        } catch (InvalidOperationException ex) {
            throw new PluginOperationException(ex.Message);
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The DI scope is intentionally NOT disposed here — it must outlive this method,
    /// since IBookScanner's resolved temp file (for archive-embedded books) is only
    /// valid while the scanner's scope is alive. Ownership passes to the returned
    /// handle: disposing it disposes both the resolved file and the scope together.
    /// </remarks>
    public async Task<ResolvedBookFileHandle> ResolveBookFileAsync(long bookId, CancellationToken ct = default) {
        var scope = scopeFactory.CreateAsyncScope();
        try {
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var scanner = scope.ServiceProvider.GetRequiredService<IBookScanner>();

            var book = await uow.Books.GetByIdAsync(bookId, ct)
                       ?? throw new PluginOperationException($"Book {bookId} not found.");

            var resolved = await scanner.ResolveFileAsync(book.FilePath, ct);

            return new ResolvedBookFileHandle(resolved.Path, async () => {
                await resolved.DisposeAsync();
                await scope.DisposeAsync();
            });
        } catch {
            await scope.DisposeAsync();
            throw;
        }
    }

    public async Task RequestRenameAsync(long bookId, string newRelativePath, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var fileService = scope.ServiceProvider.GetRequiredService<IBookFileService>();
        var layout = scope.ServiceProvider.GetRequiredService<LibraryLayout>();

        var book = await uow.Books.GetByIdAsync(bookId, ct)
                   ?? throw new PluginOperationException($"Book {bookId} not found.");

        var oldStoredPath = book.FilePath;
        string newStoredPath;

        // The new archive is written first and the old one removed last, so a failure at any
        // point leaves the book with a valid file on disk.
        try {
            var newFolder = Path.GetFullPath(Path.Combine(layout.RootFolder, Path.GetDirectoryName(newRelativePath) ?? string.Empty));
            if (!FolderPaths.IsInside(newFolder, layout.RootFolder))
                throw new InvalidOperationException($"'{newRelativePath}' is outside the library folder.");

            newStoredPath = await fileService.StoreAsArchiveAsync(oldStoredPath, newFolder, Path.GetFileName(newRelativePath), ct);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) {
            throw new PluginOperationException($"Cannot rename book {bookId} to '{newRelativePath}': {ex.Message}");
        }

        book.FilePath = newStoredPath;
        try {
            await uow.SaveChangesAsync(ct);
        } catch {
            // The record still points to the old file, which is intact: only the new copy is undone.
            await fileService.DeleteArchiveAsync(newStoredPath, CancellationToken.None);
            throw;
        }

        // Best-effort: the book already points to the new file.
        await fileService.DeleteArchiveAsync(oldStoredPath, ct);

        // Prune the folders the book left behind (e.g. the old author folder after a folder rename).
        await fileService.PruneEmptyParentFoldersAsync([oldStoredPath], layout.RootFolder, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The physical file is removed first and the database record second: if the file cannot
    /// be deleted (e.g. it is locked), the record is kept and an error is thrown, so the
    /// library never loses track of a file that is still on disk. Authors left without books
    /// are cleaned up by the shared DeleteBooks use case, which keeps that logic in one place.
    /// Folders left empty by the deletion are pruned last.
    /// </remarks>
    public async Task RequestDeleteAsync(long bookId, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var fileService = scope.ServiceProvider.GetRequiredService<IBookFileService>();
        var layout = scope.ServiceProvider.GetRequiredService<LibraryLayout>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var book = await uow.Books.GetByIdAsync(bookId, ct)
                   ?? throw new PluginOperationException($"Book {bookId} not found.");
        var storedPath = book.FilePath;

        await DeletePhysicalFileAsync(fileService, storedPath, ct);

        // The file is already gone, so the use case only has to remove the record and orphaned authors.
        await mediator.Send(new DeleteBooksCommand([bookId], DeleteFiles: false), ct);

        // Best-effort: the book is already gone, so leftover empty folders must not fail the operation.
        await fileService.PruneEmptyParentFoldersAsync([storedPath], layout.RootFolder, ct);

        // The UI cannot see this change on its own, so tell it to reload.
        WeakReferenceMessenger.Default.Send(new LibraryChangedMessage());
    }

    /// <summary>
    /// Deletes the file behind a stored book path (the whole single-entry archive for archived
    /// books) and throws if it is still on disk afterwards.
    /// </summary>
    private static async Task DeletePhysicalFileAsync(IBookFileService fileService, string storedPath, CancellationToken ct) {
        var archivePath = ArchiveEntryPath.Parse(storedPath).ArchivePath;

        try {
            await fileService.DeleteArchiveAsync(storedPath, ct);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            throw new PluginOperationException($"Cannot delete '{archivePath}': {ex.Message}");
        }

        // DeleteArchiveAsync is best-effort for the UI flow and may swallow errors,
        // so the outcome is verified explicitly.
        if (File.Exists(archivePath))
            throw new PluginOperationException($"Cannot delete '{archivePath}': the file is still present (it may be in use).");
    }
}
