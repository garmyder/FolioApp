// src/UI/Services/DropboxStatusReporter.cs

using CommunityToolkit.Mvvm.Messaging;
using Folio.Core.Interfaces;
using Folio.Plugins;

namespace Folio.UI.Services;

/// <summary>
/// Shows dropbox activity in the status bar and asks the main window to refresh after imports.
/// Stays silent while another operation (e.g. a plugin) owns the progress bar.
/// </summary>
internal sealed class DropboxStatusReporter(IStatusBarService statusBar) : IDropboxActivityReporter {
    private const int MaxTitleLength = 60;

    // Touched only on the UI thread: every member goes through RunOnUi (a FIFO queue).
    private bool _ownsBar;

    /// <inheritdoc />
    public void PassStarted() => RunOnUi(() => {
        _ownsBar = !statusBar.IsBusy;
        if (_ownsBar)
            statusBar.ReportProgress("Dropbox: scanning…");
    });

    /// <inheritdoc />
    public void PassProgress(DropboxProgress progress) => RunOnUi(() => {
        if (!_ownsBar) return;

        var percent = progress.Total == 0 ? 0 : progress.Processed * 100.0 / progress.Total;
        statusBar.ReportProgress(
            $"Dropbox: importing {progress.Processed} of {progress.Total}{FormatTitle(progress.Title)}", percent);
    });

    /// <inheritdoc />
    public void PassCompleted(IImportReport report) => RunOnUi(() => {
        if (_ownsBar) {
            var severity = report.Failed > 0 ? StatusSeverity.Warning
                : report.Added > 0 ? StatusSeverity.Success
                : StatusSeverity.Info;

            statusBar.CompleteProgress(Summarize(report), severity);
        }

        if (report.Added > 0)
            NotifyLibraryChanged();

        _ownsBar = false;
    });

    /// <inheritdoc />
    public void PassFailed(string message) => RunOnUi(() => {
        if (_ownsBar)
            statusBar.CompleteProgress($"Dropbox import failed: {message}", StatusSeverity.Error);

        // Files imported before the failure are already in the library.
        NotifyLibraryChanged();
        _ownsBar = false;
    });

    private static string Summarize(IImportReport report) {
        var parts = new List<string>();
        if (report.Added > 0) parts.Add($"added {report.Added}");
        if (report.Skipped > 0) parts.Add($"{report.Skipped} already in library");
        if (report.Failed > 0) parts.Add($"{report.Failed} failed (see log)");

        return parts.Count == 0 ? "Dropbox: no books found" : $"Dropbox: {string.Join(", ", parts)}";
    }

    private static string FormatTitle(string? title) {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;

        var shortTitle = title.Length > MaxTitleLength ? title[..MaxTitleLength] + "…" : title;
        return $" — {shortTitle}";
    }

    private static void NotifyLibraryChanged() =>
        WeakReferenceMessenger.Default.Send(new LibraryChangedMessage());

    private static void RunOnUi(Action action) =>
        System.Windows.Application.Current?.Dispatcher.InvokeAsync(action);
}
