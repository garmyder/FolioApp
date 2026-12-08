// src/Application/Organizing/OrganizerPreviewService.cs

using System.IO;
using Folio.Contracts.Organizing;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Application.Organizing;

/// <summary>
/// Simulates the stored rules over a selection of files and folders, producing a collision-resolved,
/// groupable preview without touching the disk. A file selection runs only the file-name chain;
/// a folder selection runs only the folder-path chain.
/// </summary>
internal sealed class OrganizerPreviewService(
    IServiceScopeFactory scopeFactory,
    RenamingPlannerProvider plannerProvider,
    LibraryLayout layout) {
    // Keeps the IN (...) list of the books query well below SQLite's variable limit.
    private const int LoadChunkSize = 500;

    /// <exception cref="InvalidOperationException">The current library has no folder configured.</exception>
    public async Task<IReadOnlyList<OrganizerPreviewGroup>> PreviewAsync(
        IReadOnlyList<OrganizerPreviewSelection> selections, CancellationToken ct = default) {
        if (selections.Any(s => !s.IsFolder && s.BookIds.Count != 1))
            throw new ArgumentException("A file selection must contain exactly one book.", nameof(selections));

        var planner = await plannerProvider.GetAsync(ct);
        var root = layout.RootFolder;
        var books = await LoadBooksAsync(selections, ct);

        // Targets claimed earlier in this run count as taken, on top of the files already on disk.
        var planned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool IsOccupied(string path) => planned.Contains(path) || LibraryFiles.Exists(root, path);

        OrganizerPreviewEntry PlanBook(long bookId, PlanScope scope) {
            if (!books.TryGetValue(bookId, out var book))
                return new OrganizerPreviewEntry(bookId, string.Empty, null, RenamingPreviewStatus.Error,
                    "The book no longer exists in the library.");

            var plan = planner.Plan(NamingBookFactory.FromBook(book), layout.GetLogicalPath(book.FilePath), scope, IsOccupied);
            return new OrganizerPreviewEntry(bookId, plan.CurrentPath, plan.TargetPath, plan.Status, plan.ErrorMessage);
        }

        var groups = new List<OrganizerPreviewGroup>(selections.Count);

        for (var index = 0; index < selections.Count; index++) {
            ct.ThrowIfCancellationRequested();

            var selection = selections[index];
            var scope = selection.IsFolder ? PlanScope.FolderPath : PlanScope.FileName;
            var entries = new List<OrganizerPreviewEntry>(selection.BookIds.Count);

            foreach (var bookId in selection.BookIds) {
                var entry = PlanBook(bookId, scope);
                entries.Add(entry);

                if (entry.TargetPath is not null)
                    planned.Add(entry.TargetPath);
            }

            groups.Add(selection.IsFolder
                ? BuildFolderGroup(index, selection, entries)
                : BuildFileGroup(index, entries[0]));
        }

        return groups;
    }

    private async Task<Dictionary<long, Book>> LoadBooksAsync(
        IReadOnlyList<OrganizerPreviewSelection> selections, CancellationToken ct) {
        var ids = selections.SelectMany(s => s.BookIds).Distinct().ToList();
        var books = new Dictionary<long, Book>(ids.Count);

        await using var scope = scopeFactory.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        foreach (var chunk in ids.Chunk(LoadChunkSize)) {
            foreach (var book in await uow.Books.GetByIdsForNamingAsync(chunk, ct))
                books[book.BookId] = book;
        }

        return books;
    }

    private static OrganizerPreviewGroup BuildFileGroup(int index, OrganizerPreviewEntry entry) => new(
        index,
        Path.GetFileName(entry.CurrentPath),
        entry.TargetPath is not null ? Path.GetFileName(entry.TargetPath) : null,
        entry.TargetPath is null ? DescribeStatus(entry.Status) : null,
        [entry]);

    private static OrganizerPreviewGroup BuildFolderGroup(
        int index, OrganizerPreviewSelection selection, List<OrganizerPreviewEntry> entries) {
        // Depth of the selected folder's own segment within any book's recomputed folder path —
        // lets us compare "the renamed segment" across books even when their subfolders below it
        // differ (e.g. one book has a Series subfolder, another doesn't).
        var depthIndex = selection.RelativePath.Split('\\', StringSplitOptions.RemoveEmptyEntries).Length - 1;

        var segments = entries
            .Select(e => e.TargetPath is null
                ? null
                : GetSegmentAt(Path.GetDirectoryName(e.TargetPath) ?? string.Empty, depthIndex))
            .ToList();
        var distinctValidSegments = segments.Where(s => s is not null).Distinct().ToList();

        if (distinctValidSegments.Count == 1 && segments.All(s => s is not null))
            return new OrganizerPreviewGroup(index, selection.Name, distinctValidSegments[0], null, entries);

        var distinctStatuses = entries.Select(e => e.Status).Distinct().ToList();
        var reason = distinctStatuses.Count == 1
            ? DescribeStatus(distinctStatuses[0])
            : "mixed results";

        return new OrganizerPreviewGroup(index, selection.Name, null, reason, entries);
    }

    private static string? GetSegmentAt(string relativePath, int index) {
        var segments = relativePath.Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return index >= 0 && index < segments.Length ? segments[index] : null;
    }

    private static string DescribeStatus(RenamingPreviewStatus status) => status switch {
        RenamingPreviewStatus.Skipped => "skipped — name collision",
        RenamingPreviewStatus.Error => "error",
        _ => "no change"
    };
}
