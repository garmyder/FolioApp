// Folio.Plugins.PluginManagement/PluginManagementVm.cs

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.PluginApi;

namespace Folio.Plugins.PluginManagement;

/// <summary>
/// Lists every plugin known to the host (loaded or not) and lets the user flip each plugin's
/// auto-load flag through IPluginHostContext.Management. Plugins are never loaded or unloaded
/// at runtime, so a flag change only takes effect after the application is restarted.
/// </summary>
public sealed partial class PluginManagementVm : ObservableObject {
    private readonly IPluginHostContext _host;
    private readonly string _selfPluginId;

    public ObservableCollection<PluginRowVm> Plugins { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleAutoLoadCommand))]
    private bool _isBusy;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    /// <summary>True when at least one plugin's auto-load flag differs from its running state.</summary>
    [ObservableProperty]
    private bool _isRestartRequired;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public PluginManagementVm(IPluginHostContext host, string selfPluginId) {
        _host = host;
        _selfPluginId = selfPluginId;
        Refresh();
    }

    [RelayCommand]
    private void Refresh() {
        var infos = _host.Management.GetAvailablePlugins();

        Plugins.Clear();
        foreach (var info in infos.OrderBy(p => p.Name))
            Plugins.Add(new PluginRowVm(info, info.Id == _selfPluginId));

        IsRestartRequired = Plugins.Any(p => p.IsRestartPending);
    }

    [RelayCommand(CanExecute = nameof(CanToggleAutoLoad))]
    private async Task ToggleAutoLoadAsync(PluginRowVm? row, CancellationToken ct = default) {
        if (row is null) return;

        IsBusy = true;
        ErrorMessage = null;
        try {
            var result = await _host.Management.SetAutoLoadAsync(row.Id, !row.IsAutoLoadEnabled, ct);
            if (!result.IsSuccess)
                ErrorMessage = result.Error;
        } finally {
            IsBusy = false;
            Refresh();
        }
    }

    private bool CanToggleAutoLoad(PluginRowVm? row) => !IsBusy;
}
