// src/UI/Services/OsBookOpener.cs

using System.Diagnostics;
using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.UI.Services;

/// <summary>Opens a book file with the application the OS associates with its extension.</summary>
public sealed class OsBookOpener(IServiceScopeFactory scopeFactory) {
    private static readonly string TempRoot = Path.Combine(Path.GetTempPath(), "Folio", "open");

    /// <summary>Opens the book with the OS default application; throws when the file is missing or no application is associated.</summary>
    public async Task OpenAsync(long bookId, CancellationToken ct = default) {
        var path = await PrepareFileAsync(bookId, ct);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    /// <summary>Deletes temp copies left by earlier sessions; copies still opened by a program are skipped.</summary>
    public static void CleanupTemp() {
        if (!Directory.Exists(TempRoot)) return;

        foreach (var dir in Directory.EnumerateDirectories(TempRoot)) {
            try {
                // Copies are read-only, which would make the recursive delete fail.
                foreach (var file in Directory.EnumerateFiles(dir))
                    File.SetAttributes(file, FileAttributes.Normal);

                Directory.Delete(dir, recursive: true);
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                // Still in use by an external program; the next start retries.
            }
        }
    }

    // A plain file is opened in place. A book stored in a zip is extracted through the scanner (the same zip-aware
    // path the plugins use) and copied to a temp folder that outlives this call, because the external program keeps it open.
    private async Task<string> PrepareFileAsync(long bookId, CancellationToken ct) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var book = await uow.Books.GetByIdAsync(bookId, ct)
                   ?? throw new InvalidOperationException($"Book {bookId} not found.");
        var stored = ArchiveEntryPath.Parse(book.FilePath);

        if (!stored.IsArchived)
            return File.Exists(stored.ArchivePath)
                ? stored.ArchivePath
                : throw new FileNotFoundException($"Book file not found: {stored.ArchivePath}");

        var scanner = scope.ServiceProvider.GetRequiredService<IBookScanner>();
        await using var resolved = await scanner.ResolveFileAsync(book.FilePath, ct);

        // A unique folder per opening keeps the original file name, so the program's window title stays meaningful.
        var folder = Directory.CreateDirectory(Path.Combine(TempRoot, Guid.NewGuid().ToString("N")));
        var target = Path.Combine(folder.FullName, Path.GetFileName(stored.EntryName!));

        File.Copy(resolved.Path, target);

        // Edits made in the external program never return to the zip, so the program is warned on save.
        File.SetAttributes(target, FileAttributes.ReadOnly);

        return target;
    }
}
