// src/Plugins/PluginLifecycleService.cs

using System.Collections.Concurrent;
using Folio.PluginApi;
using Folio.PluginHost;
using Microsoft.Extensions.Logging;

namespace Folio.Plugins;

/// <summary>
/// Host-side implementation of <see cref="IPluginManagementApi"/>. Plugins are loaded once at
/// startup and never unloaded at runtime, so this service only reports plugin state and persists
/// the auto-load flag, which takes effect on the next application start.
/// </summary>
public sealed class PluginLifecycleService(
    PluginManager pluginManager,
    PluginDiscovery discovery,
    PluginAutoLoadStore autoLoadStore,
    Lazy<PluginHostContextFactory> hostContextFactory,
    ILogger<PluginLifecycleService> logger) : IPluginManagementApi {
    private readonly ConcurrentDictionary<string, string> _faults = new();

    public IReadOnlyList<PluginInfo> GetAvailablePlugins() {
        var loadedIds = pluginManager.LoadedPlugins.Select(h => h.Id).ToHashSet();

        return discovery.Discover(PluginPaths.RootFolder)
            .Where(d => d.IsValid)
            .Select(d => ToPluginInfo(d.Manifest!, loadedIds))
            .ToList();
    }

    public IReadOnlyList<PluginInfo> GetLoadedPlugins() =>
        GetAvailablePlugins().Where(p => p.State == PluginState.Enabled).ToList();

    /// <summary>
    /// Toggles whether a plugin participates in the host's load-on-startup sequence.
    /// Disabling a currently-loaded plugin unloads it first — "disabled" means the plugin
    /// is not running, not merely that it won't restart next time. Enabling only clears
    /// the flag; the caller must issue a separate LoadAsync to actually start the plugin.
    /// </summary>
    /// <summary>Persists the auto-load flag; the change applies on the next application start.</summary>
    public async Task<PluginOperationResult> SetAutoLoadAsync(string pluginId, bool enabled, CancellationToken ct = default) {
        await autoLoadStore.SetAutoLoadAsync(pluginId, enabled);
        return PluginOperationResult.Success(pluginId);
    }

    internal async Task<PluginOperationResult> LoadAndActivateAsync(DiscoveredPlugin discovered, CancellationToken ct) {
        var loadOutcome = pluginManager.Load(discovered);
        if (!loadOutcome.IsSuccess) {
            _faults[loadOutcome.PluginId!] = loadOutcome.Error!;
            logger.LogError("Plugin '{PluginId}' failed to load: {Error}", loadOutcome.PluginId, loadOutcome.Error);
            return PluginOperationResult.Failure(loadOutcome.PluginId!, loadOutcome.Error!);
        }

        var handle = loadOutcome.Handle!;
        var pluginId = handle.Id;
        var hostContext = hostContextFactory.Value.Create(handle);

        var activation = await pluginManager.ActivateAsync(handle, hostContext, ct);

        if (!activation.IsSuccess) {
            _faults[activation.PluginId] = activation.Error!;
            logger.LogError("Plugin '{PluginId}' threw during activation: {Error}", activation.PluginId, activation.Error);
            return PluginOperationResult.Failure(activation.PluginId, activation.Error!);
        }

        _faults.TryRemove(pluginId, out _);
        logger.LogInformation("Plugin '{PluginId}' loaded and enabled", pluginId);
        return PluginOperationResult.Success(pluginId);
    }

    private PluginInfo ToPluginInfo(PluginManifest manifest, HashSet<string> loadedIds) {
        var version = Version.TryParse(manifest.Version, out var v) ? v : new Version(0, 0, 0, 0);
        var state = loadedIds.Contains(manifest.Id)
            ? PluginState.Enabled
            : _faults.ContainsKey(manifest.Id)
                ? PluginState.Faulted
                : PluginState.NotLoaded;

        return new PluginInfo(manifest.Id, manifest.Name, version, state, !autoLoadStore.IsAutoLoadDisabled(manifest.Id));
    }
}
