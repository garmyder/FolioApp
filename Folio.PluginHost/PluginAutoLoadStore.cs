// Folio.PluginHost/PluginAutoLoadStore.cs

using System.Text.Json;

namespace Folio.PluginHost;

/// <summary>
/// Persists which plugins are excluded from the automatic load-on-startup sequence, via a
/// flat list of plugin ids in plugins/disabled.json. Kept separate from each plugin's own
/// plugin.json (owned by the plugin's own installer/updater) and from AppSettings (host
/// configuration, not plugin-specific).
/// </summary>
public sealed class PluginAutoLoadStore {
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath = Path.Combine(PluginPaths.RootFolder, "disabled.json");
    private readonly object _gate = new();
    private HashSet<string>? _disabledIds;

    public bool IsAutoLoadDisabled(string pluginId) {
        lock (_gate) {
            return LoadOrGetCached().Contains(pluginId);
        }
    }

    public async Task SetAutoLoadAsync(string pluginId, bool enabled) {
        string[] snapshot;
        lock (_gate) {
            var ids = LoadOrGetCached();
            if (enabled) ids.Remove(pluginId);
            else ids.Add(pluginId);
            snapshot = ids.ToArray();
        }

        Directory.CreateDirectory(PluginPaths.RootFolder);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions);
    }

    private HashSet<string> LoadOrGetCached() {
        if (_disabledIds is not null)
            return _disabledIds;

        if (!File.Exists(_filePath))
            return _disabledIds = [];

        try {
            var json = File.ReadAllText(_filePath);
            var ids = JsonSerializer.Deserialize<string[]>(json) ?? [];
            return _disabledIds = [.. ids];
        } catch (JsonException) {
            // Corrupt file: fail open (nothing disabled) rather than block all plugin loading.
            return _disabledIds = [];
        }
    }
}
