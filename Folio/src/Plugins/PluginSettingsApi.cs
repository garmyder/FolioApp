// src/Plugins/PluginSettingsApi.cs

using System.IO;
using System.Text.Json;
using Folio.PluginApi;

namespace Folio.Plugins;

/// <summary>
/// File-backed settings store for a single plugin — one settings.json
/// per plugin folder, next to plugin.json.
/// </summary>
internal sealed class PluginSettingsApi(string pluginDirectory) : ISettingsRegistrationApi {
    private string SettingsPath => Path.Combine(pluginDirectory, "settings.json");

    public async Task<T?> LoadAsync<T>(CancellationToken ct = default) where T : class {
        if (!File.Exists(SettingsPath)) return null;

        await using var fs = File.OpenRead(SettingsPath);
        return await JsonSerializer.DeserializeAsync<T>(fs, cancellationToken: ct);
    }

    public async Task SaveAsync<T>(T settings, CancellationToken ct = default) where T : class {
        await using var fs = File.Create(SettingsPath);
        await JsonSerializer.SerializeAsync(fs, settings, cancellationToken: ct);
    }
}
