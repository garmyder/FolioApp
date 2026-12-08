// Folio.Plugins.Converter/ConverterRowVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts;
using Folio.Plugins.Converter.Engines;
using Folio.Plugins.Converter.Profiles;
using Microsoft.Win32;

namespace Folio.Plugins.Converter;

/// <summary>Editable table row for one converter profile.</summary>
public sealed partial class ConverterRowVm : ObservableObject {
    private readonly ConverterProfile _source;

    [ObservableProperty] private string _displayName;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Status))] private bool _enabled;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Status))] private string _exePath;
    [ObservableProperty] private int _priority;
    [ObservableProperty] private int _timeoutSeconds;
    /// <summary>UI-only state: whether the parameters panel under the row is open (not persisted).</summary>
    [ObservableProperty] private bool _isExpanded;

    public ConverterRowVm(ConverterProfile profile, bool isPreset) {
        _source = profile;
        IsPreset = isPreset;
        _displayName = profile.DisplayName;
        _enabled = profile.Enabled;
        _exePath = profile.ExePath;
        _priority = profile.Priority;
        _timeoutSeconds = profile.TimeoutSeconds;

        // Catalog routes are read-only; only custom profiles can change arguments.
        Routes = profile.Routes.Select(r => new RouteRowVm(r, isArgsReadOnly: isPreset)).ToList();
        RoutesSummary = string.Join("; ", Routes
            .GroupBy(r => r.From)
            .Select(g => $"{Label(g.Key)} → {string.Join(", ", g.Select(r => Label(r.To)))}"));
    }

    public string Id => _source.Id;
    public bool IsPreset { get; }
    public IReadOnlyList<RouteRowVm> Routes { get; }
    public string RoutesSummary { get; }

    /// <summary>False for converters that run inside the application and have no executable.</summary>
    public bool UsesExecutable => _source.Engine != ConverterEngine.Native;

    /// <summary>True for converters that run inside the application and have no executable.</summary>
    public bool IsBuiltIn => _source.Engine == ConverterEngine.Native;

    /// <summary>Off, No routes (no module offers any), Not found (executable is missing) or OK.</summary>
    public string Status => !Enabled ? "Off"
        : IsBuiltIn ? Routes.Count == 0 ? "No routes" : "OK"
        : ExecutableLocator.Resolve(ExePath) is null ? "Not found" : "OK";

    public ConverterProfile ToProfile() => _source with {
        DisplayName = DisplayName,
        Enabled = Enabled,
        ExePath = ExePath,
        Priority = Priority,
        TimeoutSeconds = TimeoutSeconds,
        Routes = Routes.Select(r => r.ToRoute()).ToList()
    };

    [RelayCommand]
    private void BrowseExe() {
        var dialog = new OpenFileDialog { Filter = "Executable (*.exe)|*.exe" };
        if (dialog.ShowDialog() == true)
            ExePath = dialog.FileName;
    }

    private static string Label(BookFormat format) => format.ToCode().ToUpperInvariant();
}
