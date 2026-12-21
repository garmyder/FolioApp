// src/Infrastructure/Services/ImportService.cs

using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

internal sealed class ImportService(
    IBookScanner scanner,
    ImportSessionFactory sessionFactory,
    LibraryDbContext db,
    ILibraryWorkGate gate,
    ILogger<ImportService> logger) : IImportService {
    public async Task<ImportReport> ImportAsync(
        string directoryPath,
        ScanOptions options,
        IProgress<ImportProgressEvent>? progress = null,
        CancellationToken ct = default) {
        // Exclusive access to the library: no dropbox pass or library switch runs meanwhile.
        using var lease = await gate.EnterAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        try {
            if (options.Mode == ImportMode.Recreate)
                await ClearLibraryAsync(ct);

            var results = new List<ImportProgressEvent>();
            var report = await ExecuteImportAsync(directoryPath, options, progress, ct);
            await transaction.CommitAsync(ct);

            logger.LogInformation(
                "Import completed [{Mode}] - added: {Added}, updated: {Updated}, skipped: {Skipped}, " +
                "removed: {Removed}, failed: {Failed}",
                options.Mode, report.Added, report.Updated, report.Skipped, report.Removed, report.Failed);

            return report;
        } catch (OperationCanceledException) {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogWarning("Import cancelled - all changes rolled back");
            throw;
        } catch (Exception ex) {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "Import failed - all changes rolled back");
            throw;
        }
    }

    // ── Recreate helpers ──────────────────────────────────────────────────

    private async Task ClearLibraryAsync(CancellationToken ct) {
        await ExecuteSqlAsync("PRAGMA foreign_keys = OFF", ct);
        try {
            await ExecuteSqlAsync("DELETE FROM BookGenres", ct);
            await ExecuteSqlAsync("DELETE FROM BookAuthors", ct);
            await ExecuteSqlAsync("DELETE FROM BookTags", ct);
            await ExecuteSqlAsync("DELETE FROM Books", ct);
            await ExecuteSqlAsync("DELETE FROM Authors", ct);
            await ExecuteSqlAsync("DELETE FROM Series", ct);
        } finally {
            await ExecuteSqlAsync("PRAGMA foreign_keys = ON", ct);
        }

        logger.LogInformation("Library content cleared for Recreate import");
    }

    private Task ExecuteSqlAsync(string sql, CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync(sql, ct);

    // ── Core logic ────────────────────────────────────────────────────────

    private async Task<ImportReport> ExecuteImportAsync(
        string directoryPath,
        ScanOptions options,
        IProgress<ImportProgressEvent>? progress,
        CancellationToken ct) {
        // Created after the optional Recreate clear, so the indexes reflect the actual DB state.
        var session = await sessionFactory.CreateAsync(ct);

        await foreach (var file in scanner.ScanAsync(directoryPath, options, ct))
            progress?.Report(await session.ProcessAsync(file, ct));

        var removed = 0;
        if (options is { Mode: ImportMode.Update, RemoveMissing: true })
            removed = await RemoveMissingBooksAsync(session, directoryPath, options.Recursive, ct);

        await session.SaveChangesAsync(ct);
        return session.BuildReport(removed);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private async Task<int> RemoveMissingBooksAsync(
        ImportSession session, string directory, bool recursive, CancellationToken ct) {
        var option = recursive
            ? SearchOption.AllDirectories
            : SearchOption.TopDirectoryOnly;

        var presentPaths = Directory
            .EnumerateFiles(directory, "*.*", option)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var booksInDir = await db.Books
            .Include(b => b.Authors) // their authors are highlighted as changed
            .Where(b => b.FilePath.StartsWith(directory))
            .ToListAsync(ct);

        var missing = booksInDir
            .Where(b => !IsPresent(b.FilePath, presentPaths))
            .ToList();

        session.RecordRemoved(missing);
        db.Books.RemoveRange(missing);
        return missing.Count;
    }

    private static bool IsPresent(string filePath, HashSet<string> presentPaths) {
        var sep = filePath.IndexOf("::", StringComparison.Ordinal);
        var realPath = sep >= 0 ? filePath[..sep] : filePath;
        return presentPaths.Contains(realPath);
    }
}
