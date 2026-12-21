// src/UI/ViewModels/Settings/LibraryPathsSettingsVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Core.Settings;

namespace Folio.UI.ViewModels.Settings;

/// <summary>
/// Settings section: import folder and dropbox folder for each known library,
/// plus the dropbox poll interval.
/// </summary>
public sealed partial class LibraryPathsSettingsVm : ObservableObject, ISettingsSectionVm, IAsyncLoadable, IApplyable {
    private readonly AppSettings _settings;

    public string DisplayName => "Library Paths";

    /// <summary>Working copy — kept in sync with <see cref="AppSettings"/> only via Apply/Commit.</summary>
    public ObservableCollection<LibraryImportRowVm> LibraryImportPaths { get; } = [];

    [ObservableProperty] private bool _isDirty;

    /// <summary>Seconds between dropbox checks; clamped to the allowed range on commit.</summary>
    [ObservableProperty] private int _dropboxPollIntervalSeconds;

    public LibraryPathsSettingsVm(AppSettings settings) {
        _settings = settings;
    }

    /// <summary>Reloads the working copy from AppSettings — called every time this section is opened.</summary>
    public Task LoadAsync(CancellationToken ct = default) {
        foreach (var row in LibraryImportPaths)
            row.PropertyChanged -= OnRowChanged;

        LibraryImportPaths.Clear();

        foreach (var path in _settings.RecentLibraries) {
            var row = new LibraryImportRowVm {
                LibraryFilePath = path,
                ImportFolder = _settings.ImportFolderByLibrary.GetValueOrDefault(path),
                DropboxFolder = _settings.DropboxFolderByLibrary.GetValueOrDefault(path)
            };
            row.PropertyChanged += OnRowChanged;
            LibraryImportPaths.Add(row);
        }

        DropboxPollIntervalSeconds = _settings.DropboxPollIntervalSeconds;

        IsDirty = false;
        return Task.CompletedTask;
    }

    partial void OnDropboxPollIntervalSecondsChanged(int value) => IsDirty = true;

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName is nameof(LibraryImportRowVm.ImportFolder) or nameof(LibraryImportRowVm.DropboxFolder))
            IsDirty = true;
    }

    /// <inheritdoc/>
    public Task ApplyAsync(CancellationToken ct = default) {
        Commit();
        IsDirty = false;
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void Commit() {
        // Maps are swapped as a whole, not edited in place: the dropbox watcher reads them
        // from a background thread.
        _settings.ImportFolderByLibrary = BuildFolderMap(_settings.ImportFolderByLibrary, row => row.ImportFolder);
        _settings.DropboxFolderByLibrary = BuildFolderMap(_settings.DropboxFolderByLibrary, row => row.DropboxFolder);

        var interval = Math.Clamp(
            DropboxPollIntervalSeconds,
            AppSettings.MinDropboxPollIntervalSeconds,
            AppSettings.MaxDropboxPollIntervalSeconds);

        _settings.DropboxPollIntervalSeconds = interval;
        DropboxPollIntervalSeconds = interval; // shows the clamped value if the input was out of range
    }

    /// <summary>
    /// Copies <paramref name="current"/> and applies every row on top: a set folder is written,
    /// a cleared one is removed.
    /// </summary>
    private Dictionary<string, string> BuildFolderMap(
        Dictionary<string, string> current, Func<LibraryImportRowVm, string?> folderOf) {
        var map = new Dictionary<string, string>(current, StringComparer.OrdinalIgnoreCase);

        foreach (var row in LibraryImportPaths) {
            if (folderOf(row) is { } folder)
                map[row.LibraryFilePath] = folder;
            else
                map.Remove(row.LibraryFilePath);
        }

        return map;
    }
}
