// src/UI/Services/StatusBarService.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.Services;

/// <inheritdoc cref="IStatusBarService"/>
internal sealed partial class StatusBarService : ObservableObject, IStatusBarService {
    [ObservableProperty] private string _message = "Ready";
    [ObservableProperty] private StatusSeverity _severity = StatusSeverity.Info;
    [ObservableProperty] private string? _libraryName;
    [ObservableProperty] private string _libraryCountText = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private double _progressPercent;
    [ObservableProperty] private bool _isProgressIndeterminate;

    private int _libraryBookCount;

    /// <inheritdoc/>
    public void ShowMessage(string message, StatusSeverity severity = StatusSeverity.Info) {
        Message = message;
        Severity = severity;
    }

    /// <inheritdoc/>
    public void ReportProgress(string operationLabel, double? percent = null) {
        IsBusy = true;
        Message = operationLabel;
        Severity = StatusSeverity.Info;
        IsProgressIndeterminate = percent is null;
        ProgressPercent = percent ?? 0;
    }

    /// <inheritdoc/>
    public void CompleteProgress(string? finalMessage = null, StatusSeverity severity = StatusSeverity.Success) {
        IsBusy = false;
        ProgressPercent = 0;
        IsProgressIndeterminate = false;
        if (finalMessage is not null) ShowMessage(finalMessage, severity);
    }

    /// <inheritdoc/>
    public void SetLibraryBookCount(int total) {
        _libraryBookCount = Math.Max(0, total);
        LibraryCountText = FormatBookCount();
    }

    /// <inheritdoc/>
    public void AdjustLibraryBookCount(int delta) => SetLibraryBookCount(_libraryBookCount + delta);

    /// <inheritdoc/>
    public void SetCurrentLibraryName(string? name) => LibraryName = name;

    /// <inheritdoc/>
    public void Reset() {
        Message = "Ready";
        Severity = StatusSeverity.Info;
        IsBusy = false;
        ProgressPercent = 0;
        // LibraryName/LibraryCountText intentionally untouched — global state, not tab context.
    }

    private string FormatBookCount() =>
        $"{_libraryBookCount:N0} book{(_libraryBookCount == 1 ? "" : "s")}";
}
