// src/UI/ViewModels/ImportWindowVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.UI.Controls;
using Folio.UI.Models;
using Folio.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace Folio.UI.ViewModels;

public enum ImportPhase {
    Idle,
    Counting,
    Importing,
    Done,
    Cancelled,
    Failed
}

public partial class ImportWindowVm : ObservableObject {
    private readonly IBookScanner _scanner;
    private readonly IImportService _importService;
    private readonly ILogger<ImportWindowVm> _logger;
    private readonly AppSettings _settings;
    private readonly ObservableCollection<ImportLogEntry> _logEntries = [];
    private CancellationTokenSource? _cts;
    public IReadOnlyList<ColumnVisibilityVm> LogColumns { get; private set; }

    // ── Observable properties ─────────────────────────────────────────────

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartImportCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelImportCommand))]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyPropertyChangedFor(nameof(IsCountingPhase))]
    [NotifyPropertyChangedFor(nameof(ShowProgressBar))]
    [NotifyPropertyChangedFor(nameof(IsFinished))]
    [NotifyCanExecuteChangedFor(nameof(SaveLogCommand))]
    private ImportPhase _phase = ImportPhase.Idle;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(StartImportCommand))]
    private string _folderPath = string.Empty;

    [ObservableProperty] private bool _recursive = true;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(IsRemoveMissingAvailable))]
    private ImportMode _importMode = ImportMode.Update;

    [ObservableProperty] private string _logSearch = string.Empty;

    private readonly IImportLogExporter _logExporter;

    /// <summary>
    /// "Remove missing" checkbox is only relevant in Update mode.
    /// Automatically disabled in Recreate mode.
    /// </summary>
    public bool IsRemoveMissingAvailable => ImportMode == ImportMode.Update;

    [ObservableProperty] private bool _removeMissing = true;
    [ObservableProperty] private int _totalBooks;
    [ObservableProperty] private int _processedBooks;
    [ObservableProperty] private int _countedSoFar;
    [ObservableProperty] private string _statusText = "Select a folder to start import.";

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasReport))]
    private ImportReport? _report;

    /// <summary>
    /// Active log filter. <c>null</c> = show all entries.
    /// Changing this value automatically refreshes <see cref="LogView"/>.
    /// </summary>
    [ObservableProperty] private ImportStatus? _logFilter;

    partial void OnLogSearchChanged(string value) => LogView.Refresh();
    partial void OnLogFilterChanged(ImportStatus? value) => LogView.Refresh();

    // ── Computed properties ───────────────────────────────────────────────

    public bool IsBusy => Phase is ImportPhase.Counting or ImportPhase.Importing;
    public bool IsNotBusy => !IsBusy;
    public bool IsCountingPhase => Phase == ImportPhase.Counting;

    public bool ShowProgressBar => Phase is ImportPhase.Importing or ImportPhase.Done
        or ImportPhase.Cancelled or ImportPhase.Failed;

    public bool IsFinished => Phase is ImportPhase.Done or ImportPhase.Cancelled or ImportPhase.Failed;
    public bool HasReport => Report is not null;

    /// <summary>Segments added one by one during import — bound to <see cref="SegmentedProgressBar"/>.</summary>
    public ObservableCollection<ImportSegment> Segments { get; } = [];

    /// <summary>Filtered view over log entries — bound to the Log tab DataGrid.</summary>
    public ICollectionView LogView { get; }

    // ── Constructor ───────────────────────────────────────────────────────

    public ImportWindowVm(
        IBookScanner scanner,
        IImportService importService,
        ILogger<ImportWindowVm> logger,
        IImportLogExporter logExporter,
        AppSettings settings) {
        _scanner = scanner;
        _importService = importService;
        _logger = logger;
        _logExporter = logExporter;
        _settings = settings;

        if (settings.CurrentLibraryFilePath is { } libraryPath
            && settings.ImportFolderByLibrary.TryGetValue(libraryPath, out var folder))
            FolderPath = folder;

        LogView = CollectionViewSource.GetDefaultView(_logEntries);
        LogView.Filter = o => o is ImportLogEntry e
                              && (LogFilter is null || e.Status == LogFilter)
                              && (string.IsNullOrWhiteSpace(LogSearch)
                                  || e.StatusLabel.Contains(LogSearch, StringComparison.OrdinalIgnoreCase)
                                  || (e.Author?.Contains(LogSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                                  || (e.Title?.Contains(LogSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                                  || (e.FilePath?.Contains(LogSearch, StringComparison.OrdinalIgnoreCase) ?? false)
                                  || (e.Error?.Contains(LogSearch, StringComparison.OrdinalIgnoreCase) ?? false));

        LogView.CollectionChanged += (_, _) => SaveLogCommand.NotifyCanExecuteChanged();

        LogColumns = [
            new ColumnVisibilityVm("Status"),
            new ColumnVisibilityVm("Author"),
            new ColumnVisibilityVm("Title"),
            new ColumnVisibilityVm("File Path"),
            new ColumnVisibilityVm("Error"),
        ];
    }

    // ── Commands ──────────────────────────────────────────────────────────

    [RelayCommand]
    private void BrowseFolder() {
        var dialog = new SaveFileDialog {
            Title = "Save Import Log",
            // Open in the application logs folder by default.
            InitialDirectory = Path.GetDirectoryName(LogPaths.FilePath)!,
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"import_{DateTime.Now:yyyy-MM-dd_HH-mm}.csv"
        };
        if (dialog.ShowDialog() != true) return; // cancelled by the user

        try {
            _logExporter.ExportAsync(dialog.FileName, LogView.Cast<ImportLogEntry>().ToList());
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            _logger.LogWarning(ex, "Could not save the import log to '{FilePath}'", dialog.FileName);
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Save failed",
                ex.Message,
                severity: DialogSeverity.Error);
        }
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartImportAsync() {
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        Segments.Clear();
        _logEntries.Clear();
        TotalBooks = 0;
        ProcessedBooks = 0;
        CountedSoFar = 0;
        Report = null;

        try {
            // Remember the chosen folder for the currently open library — persisted to disk
            // on app exit or the next Settings save, regardless of import outcome.
            if (_settings.CurrentLibraryFilePath is { } libraryPath)
                _settings.ImportFolderByLibrary[libraryPath] = FolderPath;

            var options = new ScanOptions(
                Recursive: Recursive,
                RemoveMissing: IsRemoveMissingAvailable && RemoveMissing,
                Mode: ImportMode);

            // ── Phase 1: Counting ─────────────────────────────────────────
            Phase = ImportPhase.Counting;
            StatusText = "Scanning files…";

            var countProgress = new Progress<int>(n => {
                CountedSoFar = n;
                StatusText = $"Scanning… {n} files found";
            });

            // Offload to the thread pool: CountAsync has no real await point for plain files,
            // so calling it directly would block the UI thread and delay the button's repaint.
            TotalBooks = await Task.Run(() => _scanner.CountAsync(FolderPath, options, countProgress, ct), ct);

            if (TotalBooks == 0) {
                StatusText = "No supported books found in the selected folder.";
                Phase = ImportPhase.Done;
                return;
            }

            // ── Phase 2: Importing ────────────────────────────────────────
            Phase = ImportPhase.Importing;
            StatusText = $"Importing 0 / {TotalBooks}…";

            var importProgress = new Progress<ImportProgressEvent>(evt => {
                ProcessedBooks++;
                StatusText = $"Importing {ProcessedBooks} / {TotalBooks}…";

                Segments.Add(new ImportSegment {
                    Status = evt.Status,
                    Title = evt.Title,
                    Author = evt.Author,
                    FilePath = evt.FilePath,
                    Error = evt.Error
                });

                _logEntries.Add(new ImportLogEntry(
                    evt.Status, evt.Author, evt.Title, evt.FilePath, evt.Error));
            });

            // Same reasoning — ImportAsync does heavy synchronous file I/O per item.
            Report = await Task.Run(() => _importService.ImportAsync(FolderPath, options, importProgress, ct), ct);
            Phase = ImportPhase.Done;
            StatusText = BuildSummary(Report);
            _logger.LogInformation("Import finished: {Summary}", StatusText);
        } catch (OperationCanceledException) {
            Phase = ImportPhase.Cancelled;
            StatusText = "Import cancelled — all changes rolled back.";
            _logger.LogWarning("Import cancelled by user");
        } catch (Exception ex) {
            Phase = ImportPhase.Failed;
            StatusText = $"Error: {ex.Message}";
            _logger.LogError(ex, "Import failed unexpectedly");
        } finally {
            _cts?.Dispose();
            _cts = null;
        }
    }

    private bool CanStart() => !string.IsNullOrWhiteSpace(FolderPath) && !IsBusy;

    [RelayCommand(CanExecute = nameof(IsBusy))]
    private void CancelImport() => _cts?.Cancel();

    /// <summary>
    /// Sets the active log filter. Passing the already-active status clears the filter (show all).
    /// </summary>
    [RelayCommand]
    private void SetLogFilter(ImportStatus? status) =>
        LogFilter = LogFilter == status ? null : status;

    [RelayCommand]
    private void ClearLogSearch() => LogSearch = string.Empty;

    private bool CanSaveLog() => !IsBusy && !LogView.IsEmpty;

    /// <summary>Saves the log entries, as currently filtered and sorted, to a CSV file.</summary>
    [RelayCommand(CanExecute = nameof(CanSaveLog))]
    private async Task SaveLogAsync() {
        var logsFolder = EnsureLogsFolder();
        var dialog = new SaveFileDialog {
            InitialDirectory = logsFolder,
            Title = "Save Import Log",
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"import_{DateTime.Now:yyyy-MM-dd_HH-mm}.csv"
        };
        if (dialog.ShowDialog() != true) return;

        try {
            await _logExporter.ExportAsync(dialog.FileName, LogView.Cast<ImportLogEntry>().ToList());
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            _logger.LogWarning(ex, "Could not save the import log to '{FilePath}'", dialog.FileName);
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Save failed",
                ex.Message,
                severity: DialogSeverity.Error);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private static string BuildSummary(ImportReport r) {
        var parts = new List<string> {
            $"added: {r.Added}",
            $"updated: {r.Updated}",
            $"skipped: {r.Skipped}"
        };
        if (r.Removed > 0) parts.Add($"removed: {r.Removed}");
        if (r.Failed > 0) parts.Add($"failed: {r.Failed}");
        return $"Done — {string.Join(", ", parts)}.";
    }

    /// <summary>Absolute path of the application logs folder; created if missing.</summary>
    private static string EnsureLogsFolder() {
        // Resolve against the executable folder, not the current directory (it differs under an IDE).
        var folder = Path.GetFullPath(Path.GetDirectoryName(LogPaths.FilePath)!, AppContext.BaseDirectory);
        Directory.CreateDirectory(folder);
        return folder;
    }
}
