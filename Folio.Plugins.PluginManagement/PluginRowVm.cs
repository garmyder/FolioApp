// Folio.Plugins.PluginManagement/PluginRowVm.cs

using System;
using Folio.PluginApi;

namespace Folio.Plugins.PluginManagement;

/// <summary>
/// Read-only display wrapper around a single PluginInfo snapshot for the management grid.
/// Recreated wholesale on every PluginManagementVm.Refresh() rather than mutated in place.
/// </summary>
public sealed class PluginRowVm(PluginInfo info, bool isSelf) {
    public string Id { get; } = info.Id;
    public string Name { get; } = info.Name;
    public Version Version { get; } = info.Version;
    public PluginState State { get; } = info.State;
    public bool IsAutoLoadEnabled { get; } = info.IsAutoLoadEnabled;
    public bool IsSelf { get; } = isSelf;

    public string DisplayName => IsSelf ? $"{Name} (this plugin)" : Name;

    /// <summary>True when the auto-load flag differs from the running state, so the next start will change it.</summary>
    public bool IsRestartPending => State switch {
        PluginState.Enabled => !IsAutoLoadEnabled,
        PluginState.NotLoaded => IsAutoLoadEnabled,
        _ => false
    };

    public string StateDisplay => State switch {
        PluginState.Enabled => IsRestartPending ? "Enabled (stops after restart)" : "Enabled",
        PluginState.Faulted => "Faulted",
        _ => IsRestartPending ? "Not loaded (starts after restart)" : "Not loaded"
    };

    public string EnableDisableLabel => IsAutoLoadEnabled ? "Disable" : "Enable";
}
