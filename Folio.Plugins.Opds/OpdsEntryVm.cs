// Folio.Plugins.Opds/OpdsEntryVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Plugins.Opds.Feed;

namespace Folio.Plugins.Opds;

/// <summary>
/// Presentation wrapper of a catalog entry: the texts shown in the list and in the details panel,
/// the format chosen for download and the state of the download.
/// </summary>
public sealed partial class OpdsEntryVm : ObservableObject {
    public OpdsEntryVm(OpdsEntry entry) {
        Entry = entry;
        _selectedDownload = OpdsFormats.PickPreferred(entry.Downloads);
    }

    public OpdsEntry Entry { get; }

    public string Title => Entry.Title;
    public OpdsEntryKind Kind => Entry.Kind;
    public string Summary => Entry.Summary;
    public IReadOnlyList<OpdsDownload> Downloads => Entry.Downloads;
    public IReadOnlyList<OpdsLink> RelatedLinks => Entry.RelatedLinks;

    public string AuthorsText => string.Join(", ", Entry.Authors);

    /// <summary>The line under the title in the list: the authors of a book, otherwise the first line of the description.</summary>
    public string Subtitle => Entry.Kind == OpdsEntryKind.Book ? AuthorsText : FirstLine(Entry.Summary);

    /// <summary>Language, publication date and genres on one line; empty parts are skipped.</summary>
    public string InfoText => string.Join(
        " · ",
        new[] { Entry.Language, Entry.Issued, string.Join(", ", Entry.Categories) }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>The format that will be downloaded: the preferred one until the user picks another.</summary>
    [ObservableProperty] private OpdsDownload? _selectedDownload;

    /// <summary>Short state for the list row: Queued, Downloading, 45%, Done or Failed; empty when nothing was started.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(RowStatus))]
    private string _downloadStatus = string.Empty;

    /// <summary>True when the library already has a book with this title by this author (a hint, not proof).</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(RowStatus))]
    private bool _inLibrary;

    /// <summary>The text at the right of the list row: the download state, otherwise the in-library mark.</summary>
    public string RowStatus => DownloadStatus.Length > 0 ? DownloadStatus : InLibrary ? "✓ In library" : string.Empty;

    /// <summary>Longer text for the details panel: where the file was saved, or why the download failed.</summary>
    [ObservableProperty] private string _downloadDetail = string.Empty;

    [ObservableProperty] private bool _downloadFailed;

    /// <summary>True from the moment the download is queued until it ends in any way.</summary>
    [ObservableProperty] private bool _isDownloadActive;

    private CancellationTokenSource? _downloadCts;

    /// <summary>Marks the download as queued; returns the token that <see cref="CancelDownload"/> cancels.</summary>
    public CancellationToken SetQueued() {
        _downloadCts = new CancellationTokenSource();

        IsDownloadActive = true;
        DownloadFailed = false;
        DownloadStatus = "Queued";
        DownloadDetail = string.Empty;
        return _downloadCts.Token;
    }

    /// <summary>Cancels the queued or running download; does nothing when there is none.</summary>
    public void CancelDownload() => _downloadCts?.Cancel();

    /// <summary>Percent 0-100, or null while the size is unknown. Ignored once the download has ended.</summary>
    public void SetProgress(double? percent) {
        if (!IsDownloadActive)
            return; // a late report that was posted before the download ended

        DownloadStatus = percent is { } value ? $"{value:0}%" : "Downloading";
    }

    public void SetDone(string savedPath) {
        EndDownload();
        DownloadStatus = "Done";
        DownloadDetail = $"Saved: {savedPath}";
    }

    public void SetFailed(string message) {
        EndDownload();
        DownloadFailed = true;
        DownloadStatus = "Failed";
        DownloadDetail = message;
    }

    public void SetCancelled() {
        EndDownload();
        DownloadStatus = "Cancelled";
        DownloadDetail = "The download was cancelled.";
    }

    private void EndDownload() {
        _downloadCts = null;
        IsDownloadActive = false;
    }

    private static string FirstLine(string text) => text.Split('\n', 2)[0].Trim();
}
