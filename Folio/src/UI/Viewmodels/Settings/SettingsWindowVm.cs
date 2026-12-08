// src/UI/ViewModels/Settings/SettingsWindowVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.Interfaces;
using Folio.Core.Settings;

namespace Folio.UI.ViewModels.Settings;

public sealed partial class SettingsWindowVm : ObservableObject {
    private readonly AppSettings _settings;
    private readonly ISettingsService _settingsService;

    public ObservableCollection<ISettingsSectionVm> Sections { get; }

    [ObservableProperty] private ISettingsSectionVm? _selectedSection;

    public Action<bool>? CloseDialog { get; set; }

    /// <summary>Whether the active section has unsaved changes Apply can persist.</summary>
    public bool CanApply => SelectedSection is IApplyable { IsDirty: true };

    // public SettingsWindowVm( GeneralSettingsVm general, LibraryPathsSettingsVm libraryPaths, AppSettings settings, ISettingsService settingsService) {
    //     _settings = settings;
    //     _settingsService = settingsService;
    //
    //     Sections = [general, libraryPaths];
    //     SelectedSection = Sections[0];
    // }
    public SettingsWindowVm( LibraryPathsSettingsVm libraryPaths, AppSettings settings, ISettingsService settingsService) {
        _settings = settings;
        _settingsService = settingsService;

        Sections = [libraryPaths];
        SelectedSection = Sections[0];
    }

    partial void OnSelectedSectionChanged(ISettingsSectionVm? oldValue, ISettingsSectionVm? newValue) {
        if (oldValue is IApplyable oldApplyable)
            oldApplyable.PropertyChanged -= OnActiveSectionDirtyChanged;

        if (newValue is IApplyable newApplyable)
            newApplyable.PropertyChanged += OnActiveSectionDirtyChanged;

        if (newValue is IAsyncLoadable loadable)
            _ = loadable.LoadAsync();

        NotifyApplyState();
    }

    private void OnActiveSectionDirtyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(IApplyable.IsDirty))
            NotifyApplyState();
    }

    private void NotifyApplyState() {
        OnPropertyChanged(nameof(CanApply));
        ApplyCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync() {
        if (SelectedSection is IApplyable applyable) {
            await applyable.ApplyAsync();
            NotifyApplyState(); // IsDirty just became false — button disables itself
        }

        await _settingsService.SaveAsync(_settings);
    }

    [RelayCommand]
    private async Task OkAsync() {
        foreach (var section in Sections)
            section.Commit();

        await _settingsService.SaveAsync(_settings);
        CloseDialog?.Invoke(true);
    }

    [RelayCommand]
    private void Cancel() => CloseDialog?.Invoke(false);
}
