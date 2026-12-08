// Folio.PluginApi/IPluginManagementApi.cs

namespace Folio.PluginApi;

/// <summary>
/// Host facade letting a plugin (typically a plugin-management UI plugin) enumerate the plugins
/// known to the host and control whether each one loads on startup. Plugins are never loaded or
/// unloaded at runtime, so a change takes effect after the application is restarted.
/// </summary>
public interface IPluginManagementApi {
    IReadOnlyList<PluginInfo> GetAvailablePlugins();
    IReadOnlyList<PluginInfo> GetLoadedPlugins();

    /// <summary>
    /// Flags whether a plugin participates in the host's automatic load-on-startup sequence.
    /// Does not affect the current session: the plugin keeps its current state until the next start.
    /// </summary>
    Task<PluginOperationResult> SetAutoLoadAsync(string pluginId, bool enabled, CancellationToken ct = default);
}
