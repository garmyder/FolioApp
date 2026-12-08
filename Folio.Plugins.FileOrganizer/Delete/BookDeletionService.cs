// Folio.Plugins.FileOrganizer/Delete/BookDeletionService.cs

using Folio.Contracts.DTOs;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Apply;

namespace Folio.Plugins.FileOrganizer.Delete;

/// <summary>
/// Default <see cref="IBookDeletionService"/> implementation. Deletes each book via the host
/// (file first, then the database record) and returns a per-book outcome, so the UI can
/// report failures individually instead of only an aggregate count.
/// </summary>
public sealed class BookDeletionService(IPluginHostContext host) : IBookDeletionService {
    public async Task<IReadOnlyList<BookDeletionOutcome>> DeleteAsync(IReadOnlyList<BookDto> books, CancellationToken ct = default) {
        var total = books.Count;
        var outcomes = new List<BookDeletionOutcome>(total);
        var processed = 0;

        foreach (var book in books) {
            ct.ThrowIfCancellationRequested();

            processed++;
            host.Progress.ReportProgress($"Deleting {processed}/{total}: {book.Title}", processed * 100.0 / total);

            outcomes.Add(await DeleteOneAsync(book, ct));
        }

        var failed = outcomes.Count(o => o.Status == ApplyOutcomeStatus.Failed);
        var summary = $"Deletion finished: {total - failed} succeeded, {failed} failed.";
        host.Logger.Info(summary);
        host.Progress.Complete(summary, failed > 0 ? PluginStatusSeverity.Warning : PluginStatusSeverity.Success);

        return outcomes;
    }

    private async Task<BookDeletionOutcome> DeleteOneAsync(BookDto book, CancellationToken ct) {
        try {
            await host.FileOrganizer.RequestDeleteAsync(book.BookId, ct);
            host.Logger.Info($"Deleted \"{book.Title}\".");
            return new BookDeletionOutcome { Book = book, Status = ApplyOutcomeStatus.Success };
        } catch (Exception ex) when (ex is not OperationCanceledException) {
            host.Logger.Error($"Failed to delete \"{book.Title}\": {ex.Message}");
            return new BookDeletionOutcome { Book = book, Status = ApplyOutcomeStatus.Failed, ErrorMessage = ex.Message };
        }
    }
}
