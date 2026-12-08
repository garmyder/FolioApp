// Folio.Plugins.Converter/ConverterSettingsVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.PluginApi;
using Folio.Plugins.Converter.Profiles;
using Microsoft.Win32;

namespace Folio.Plugins.Converter;

public sealed partial class ConverterSettingsVm : ObservableObject {
    private readonly ISettingsRegistrationApi _settingsApi;
    private readonly IFormatApi _formats;
    private readonly IOrganizerApi _organizer;

    [ObservableProperty] private string _outputRootDirectory = string.Empty;
    [ObservableProperty] private string _pathTemplate = "{AuthorName}\\{Title}";
    [ObservableProperty] private string _multiAuthorPathTemplate = "{AuthorName}\\{Title}";
    [ObservableProperty] private bool _transliterateFolderNames;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DuplicateCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    private ConverterRowVm? _selectedConverter;

    public ObservableCollection<ConverterRowVm> Converters { get; } = [];

    /// <summary>Placeholder tokens offered by the template text boxes' context menu (defined by the host).</summary>
    public IReadOnlyList<string> PlaceholderTokens => _organizer.PlaceholderTokens;

    public bool Confirmed { get; private set; }
    public event Action? CloseRequested;

    public ConverterSettingsVm(ISettingsRegistrationApi settingsApi, IFormatApi formats, IOrganizerApi organizer) {
        _settingsApi = settingsApi;
        _formats = formats;
        _organizer = organizer;
    }

    public async Task LoadAsync() {
        var settings = await _settingsApi.LoadAsync<ConverterSettings>() ?? new ConverterSettings();

        var presets = ConverterPresetLoader.Load(_formats);
        settings.ApplyPresets(presets);
        var presetIds = presets.Select(p => p.Id).ToHashSet();

        Converters.Clear();
        foreach (var profile in settings.Profiles)
            Converters.Add(new ConverterRowVm(profile, presetIds.Contains(profile.Id)));

        OutputRootDirectory = settings.OutputRootDirectory;
        PathTemplate = settings.PathTemplate;
        MultiAuthorPathTemplate = settings.MultiAuthorPathTemplate;
        TransliterateFolderNames = settings.TransliterateFolderNames;
    }

    // Creates an editable custom profile based on the selected one.
    [RelayCommand(CanExecute = nameof(CanDuplicate))]
    private void Duplicate() {
        var source = SelectedConverter!;
        var copy = source.ToProfile() with {
            Id = $"custom-{Guid.NewGuid():N}",
            DisplayName = $"{source.DisplayName} (copy)"
        };

        // Expanded right away so the copy's arguments can be edited at once
        var row = new ConverterRowVm(copy, isPreset: false) { IsExpanded = true };
        Converters.Insert(Converters.IndexOf(source) + 1, row);
        SelectedConverter = row;
    }

    private bool CanDuplicate() => SelectedConverter is not null;

    // Catalog presets cannot be removed, only disabled.
    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove() => Converters.Remove(SelectedConverter!);

    private bool CanRemove() => SelectedConverter is { IsPreset: false };

    [RelayCommand]
    private void BrowseOutputRoot() {
        var dialog = new OpenFolderDialog { Title = "Select output folder" };
        if (dialog.ShowDialog() == true)
            OutputRootDirectory = dialog.FolderName;
    }

    [RelayCommand]
    private async Task Save() {
        await _settingsApi.SaveAsync(new ConverterSettings {
            Profiles = Converters.Select(c => c.ToProfile()).ToList(),
            OutputRootDirectory = OutputRootDirectory,
            PathTemplate = PathTemplate,
            MultiAuthorPathTemplate = MultiAuthorPathTemplate,
            TransliterateFolderNames = TransliterateFolderNames
        });

        Confirmed = true;
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
