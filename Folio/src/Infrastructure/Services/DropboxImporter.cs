// src/Infrastructure/Services/DropboxImporter.cs

using System.IO;
using Folio.Application.Dropbox;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Core.IO;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <inheritdoc cref="IDropboxImporter"/>
internal sealed class DropboxImporter(
    IBookScanner scanner,
    ImportSessionFactory sessionFactory,
    IImportPlacementStrategy placementStrategy,
    IBookFileService files,
    DropboxIssueLog issues,
    ILogger<DropboxImporter> logger) : IDropboxImporter {
    private static readonly ScanOptions DropboxScanOptions = new(Recursive: true, RemoveMissing: false);

    /// <summary>Consecutive database failures after which the pass stops and the next poll retries.</summary>
    private const int MaxConsecutiveDbFailures = 3;

    private enum FileOutcome { Imported, NotImported, DatabaseFailure }

    /// <inheritdoc />
    public async Task<IImportReport> ImportAsync(
        string dropboxFolder,
        string libraryFolder,
        IProgress<DropboxProgress>? progress = null,
        CancellationToken ct = default) {
        // Collect everything first: archives are closed by the scanner before any file is moved.
        var scanned = new List<ScannedFile>();
        await foreach (var file in scanner.ScanAsync(dropboxFolder, DropboxScanOptions, ct))
            scanned.Add(file);

        issues.Retain(scanned.Select(f => f.FilePath));

        // The library index is not loaded here: it is loaded by the first file that really gets imported.
        var session = sessionFactory.CreateDeferred();
        var booksPerArchive = CountBooksPerArchive(scanned);
        var knownHashes = await session.FindExistingHashesAsync(
            scanned.Where(f => f.Error is null).Select(f => f.FileHash), ct);

        var consecutiveDbFailures = 0;
        var processed = 0;

        foreach (var file in scanned) {
            ct.ThrowIfCancellationRequested();

            var outcome = await ImportFileAsync(session, file, booksPerArchive, knownHashes, libraryFolder, ct);
            progress?.Report(new DropboxProgress(++processed, scanned.Count, file.Metadata?.Title));

            consecutiveDbFailures = outcome switch {
                FileOutcome.Imported => 0,
                FileOutcome.DatabaseFailure => consecutiveDbFailures + 1,
                _ => consecutiveDbFailures
            };

            if (consecutiveDbFailures < MaxConsecutiveDbFailures) continue;

            // Looks systemic (locked or unavailable database): stop hammering it, retry on the next poll.
            logger.LogError(
                "Dropbox pass stopped after {Count} consecutive database failures; {Left} file(s) wait for the next pass",
                consecutiveDbFailures, scanned.Count - processed);
            break;
        }

        await CleanUpEmptyFoldersAsync(dropboxFolder, ct);

        var report = session.BuildReport();
        // Evaluated first and always, so the outcome is remembered even when something was imported.
        var isNewOutcome = issues.IsNewSummary(scanned.Count, report.Added, report.Updated, report.Skipped, report.Failed);

        if (isNewOutcome || report.Added > 0 || report.Updated > 0)
            logger.Log(
                report.Added > 0 ? LogLevel.Information : LogLevel.Debug,
                "Dropbox pass completed - scanned: {Scanned}, added: {Added}, updated: {Updated}, skipped: {Skipped}, failed: {Failed}",
                scanned.Count, report.Added, report.Updated, report.Skipped, report.Failed);

        return report;
    }

    // ── One file ──────────────────────────────────────────────────────────

    private async Task<FileOutcome> ImportFileAsync(
        ImportSession session,
        ScannedFile file,
        IReadOnlyDictionary<string, int> booksPerArchive,
        HashSet<string> knownHashes,
        string libraryFolder,
        CancellationToken ct) {
        if (file.Error is not null) {
            Fail(session, file, file.Error); // the file stays in the dropbox
            return FileOutcome.NotImported;
        }

        var container = ArchiveEntryPath.Parse(file.FilePath);

        if (container.IsArchived && booksPerArchive[container.ArchivePath] > 1) {
            Fail(session, file,
                $"Archive contains {booksPerArchive[container.ArchivePath]} books; only single-book archives are imported.");
            return FileOutcome.NotImported;
        }

        // Duplicates (already in the library, or imported earlier in this pass) stay untouched in the dropbox.
        if (knownHashes.Contains(file.FileHash)) {
            session.RecordSkipped();
            return FileOutcome.NotImported;
        }

        string storedPath;
        try {
            storedPath = await PlaceAsync(file, container, libraryFolder, ct);
        } catch (Exception ex) when (ex is not OperationCanceledException) {
            Fail(session, file, ex.Message);
            return FileOutcome.NotImported;
        }

        try {
            // The book is registered under its final library path, not the dropbox one.
            await session.ProcessAsync(file with { FilePath = storedPath }, ct);
            await session.SaveChangesAsync(ct);
        } catch (Exception ex) {
            await files.DeleteArchiveAsync(storedPath, CancellationToken.None); // undo; the source is untouched
            session.DiscardPending();

            if (ex is OperationCanceledException) throw;

            Fail(session, file, ex.Message);
            return FileOutcome.DatabaseFailure;
        }

        // The source goes only once the book is safely in the library and the database.
        try {
            await files.DeleteArchiveAsync(file.FilePath, ct);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // The book is imported; the leftover source is treated as a duplicate on the next pass.
            Fail(session, file, $"Imported, but the source could not be removed: {ex.Message}");
        }

        knownHashes.Add(file.FileHash); // a later identical file in this pass is a duplicate
        return FileOutcome.Imported;
    }

    /// <summary>Records a failure; the same problem of the same file is logged at Warning only once.</summary>
    private void Fail(ImportSession session, ScannedFile file, string reason) =>
        session.RecordFailure(file.FilePath, reason, issues.LevelFor(file.FilePath, file.FileHash, reason));

    // ── Placement ─────────────────────────────────────────────────────────

    /// <summary>Copies the book into its place in the library and returns its new stored path.</summary>
    private async Task<string> PlaceAsync(
        ScannedFile file, ArchiveEntryPath container, string libraryFolder, CancellationToken ct) {
        var sourceName = container.IsArchived
            ? container.EntryName!
            : Path.GetFileName(container.ArchivePath);

        var placement = await placementStrategy.ResolveAsync(file.Metadata!, sourceName, libraryFolder, ct);
        if (string.IsNullOrWhiteSpace(placement.FileName))
            throw new InvalidOperationException("Placement strategy returned an empty file name.");

        var targetFolder = ResolveTargetFolder(libraryFolder, placement.RelativeFolder);
        return await files.StoreAsArchiveAsync(file.FilePath, targetFolder, placement.FileName, ct);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    /// <summary>Resolves a placement sub-folder under the library root, refusing to leave it.</summary>
    private static string ResolveTargetFolder(string libraryFolder, string relativeFolder) {
        var target = Path.GetFullPath(Path.Combine(libraryFolder, relativeFolder));

        return FolderPaths.IsInside(target, libraryFolder)
            ? Path.TrimEndingDirectorySeparator(target)
            : throw new InvalidOperationException($"Placement folder '{relativeFolder}' is outside the library folder.");
    }

    private static Dictionary<string, int> CountBooksPerArchive(IEnumerable<ScannedFile> scannedFiles) {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in scannedFiles) {
            var container = ArchiveEntryPath.Parse(file.FilePath);
            if (container.IsArchived)
                counts[container.ArchivePath] = counts.GetValueOrDefault(container.ArchivePath) + 1;
        }

        return counts;
    }

    /// <summary>
    /// Removes folders left empty after files moved out. Done per sub-folder on purpose:
    /// <see cref="IBookFileService.DeleteEmptyFolderTreeAsync"/> would also delete the dropbox root itself.
    /// </summary>
    private async Task CleanUpEmptyFoldersAsync(string dropboxFolder, CancellationToken ct) {
        foreach (var folder in Directory.EnumerateDirectories(dropboxFolder).ToList())
            await files.DeleteEmptyFolderTreeAsync(folder, ct);
    }
}
