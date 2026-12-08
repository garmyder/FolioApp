// Folio.Plugins.Opds/OpdsSettingsVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.PluginApi;
using Microsoft.Win32;

namespace Folio.Plugins.Opds;

/// <summary>The Settings tab: the catalogs with their credentials and the download folder, saved explicitly.</summary>
public sealed partial class OpdsSettingsVm : ObservableObject {
    private readonly ISettingsRegistrationApi _settingsApi;
    private readonly Func<Task> _onSaved;

    /// <param name="settingsApi">Where the settings are stored.</param>
    /// <param name="onSaved">Called after a successful save, so the Catalog tab can pick up the new catalogs.</param>
    public OpdsSettingsVm(ISettingsRegistrationApi settingsApi, Func<Task> onSaved) {
        _settingsApi = settingsApi;
        _onSaved = onSaved;

        Servers.CollectionChanged += (_, _) => IsDirty = true;
    }

    [ObservableProperty] private string _downloadFolder = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    private OpdsServerRowVm? _selectedServer;

    /// <summary>True while there are edits that are not saved yet.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(RevertCommand))]
    private bool _isDirty;

    public ObservableCollection<OpdsServerRowVm> Servers { get; } = [];

    partial void OnDownloadFolderChanged(string value) => IsDirty = true;

    /// <summary>Fills the tab from the saved settings and clears the unsaved state.</summary>
    public async Task LoadAsync() {
        var settings = await OpdsSettings.LoadAsync(_settingsApi);

        Servers.Clear();
        foreach (var server in settings.Servers)
            AddRow(new OpdsServerRowVm(server));

        DownloadFolder = settings.DownloadFolder;
        IsDirty = false;
    }

    // Added expanded, so the address and credentials can be entered at once.
    [RelayCommand]
    private void Add() {
        var row = new OpdsServerRowVm(new OpdsServer { Name = "New catalog" }) { IsExpanded = true };
        AddRow(row);
        SelectedServer = row;
    }

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove() {
        var row = SelectedServer!;
        row.PropertyChanged -= OnRowChanged;
        Servers.Remove(row);
    }

    private bool CanRemove() => SelectedServer is not null;

    [RelayCommand]
    private void BrowseDownloadFolder() {
        var dialog = new OpenFolderDialog { Title = "Select download folder" };
        if (dialog.ShowDialog() == true)
            DownloadFolder = dialog.FolderName;
    }

    [RelayCommand(CanExecute = nameof(IsDirty))]
    private async Task Save() {
        DownloadFolder = DownloadFolder.Trim();
        var folder = DownloadFolder;
        var servers = Servers.Select(s => s.ToServer()).ToList();

        // Only these two parts are replaced; the rest (the last catalog) stays as stored.
        await OpdsSettings.UpdateAsync(_settingsApi, settings => {
            settings.DownloadFolder = folder;
            settings.Servers = servers;
        });

        IsDirty = false;
        await _onSaved();
    }

    [RelayCommand(CanExecute = nameof(IsDirty))]
    private Task Revert() => LoadAsync();

    private void AddRow(OpdsServerRowVm row) {
        row.PropertyChanged += OnRowChanged;
        Servers.Add(row);
    }

    // Any edit of a row counts, except opening or closing its credentials panel.
    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName != nameof(OpdsServerRowVm.IsExpanded))
            IsDirty = true;
    }
}
