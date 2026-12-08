// Folio.Plugins.FileOrganizer/Apply/RenamingApplyService.cs

using Folio.Contracts.Organizing;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Preview;

namespace Folio.Plugins.FileOrganizer.Apply;

/// <summary>
/// Default <see cref="IRenamingApplyService"/> implementation. Renames each approved entry's
/// book file via the host's atomic rename, returning a per-entry outcome so the UI can show
/// success or failure per row instead of only an aggregate count.
/// </summary>
/// <param name="host"></param>
public sealed class RenamingApplyService(IPluginHostContext host) : IRenamingApplyService {
    public async Task<IReadOnlyList<RenamingApplyOutcome>> ApplyAsync(IReadOnlyList<RenamingPreviewEntry> approvedEntries, CancellationToken ct = default) {
        var total = approvedEntries.Count;
        var outcomes = new List<RenamingApplyOutcome>(total);
        int succeeded = 0, failed = 0, skipped = 0, processed = 0;

        foreach (var entry in approvedEntries) {
            ct.ThrowIfCancellationRequested();

            processed++;
            host.Progress.ReportProgress($"Organizing {processed}/{total}: {entry.Book.Title}", processed * 100.0 / total);

            var canApply = entry.TargetPath is not null &&
                entry.Status is RenamingPreviewStatus.WillApply or RenamingPreviewStatus.WillOverwrite;

            if (!canApply) {
                skipped++;
                outcomes.Add(new RenamingApplyOutcome { Entry = entry, Status = ApplyOutcomeStatus.Skipped });
                continue;
            }

            try {
                await host.FileOrganizer.RequestRenameAsync(entry.Book.BookId, entry.TargetPath!, ct);
                host.Logger.Info($"Renamed \"{entry.Book.Title}\" to \"{entry.TargetPath}\".");
                succeeded++;
                outcomes.Add(new RenamingApplyOutcome { Entry = entry, Status = ApplyOutcomeStatus.Success });
            } catch (Exception ex) {
                host.Logger.Error($"Failed to rename \"{entry.Book.Title}\": {ex.Message}");
                failed++;
                outcomes.Add(new RenamingApplyOutcome { Entry = entry, Status = ApplyOutcomeStatus.Failed, ErrorMessage = ex.Message });
            }
        }

        var summary = $"File organization finished: {succeeded} succeeded, {failed} failed, {skipped} skipped.";
        host.Logger.Info(summary);
        host.Progress.Complete(summary, failed > 0 ? PluginStatusSeverity.Warning : PluginStatusSeverity.Success);

        return outcomes;
    }
}
