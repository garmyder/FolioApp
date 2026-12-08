// Folio.Plugins.Opds/OpdsSettings.cs

using Folio.PluginApi;

namespace Folio.Plugins.Opds;

/// <summary>Persisted plugin settings (a plain POCO: serialization happens host-side).</summary>
public sealed class OpdsSettings {
    /// <summary>Folder that receives downloaded books; can be the library dropbox folder.</summary>
    public string DownloadFolder { get; set; } = string.Empty;

    /// <summary>Set once the preset catalogs were added, so a catalog the user removed never comes back.</summary>
    public bool PresetsSeeded { get; set; }

    /// <summary>Id of the catalog that was open last; the window opens on it again.</summary>
    public string LastServerId { get; set; } = string.Empty;

    public List<OpdsServer> Servers { get; set; } = [];

    /// <summary>Loads the saved settings (or defaults) and adds the preset catalogs on the very first load.</summary>
    public static async Task<OpdsSettings> LoadAsync(ISettingsRegistrationApi api, CancellationToken ct = default) {
        var settings = await api.LoadAsync<OpdsSettings>(ct) ?? new OpdsSettings();
        settings.SeedPresets(OpdsPresetLoader.Load());
        return settings;
    }

    /// <summary>
    /// Loads the settings, applies the change and saves them, so the parts the change does not touch
    /// (for example the last catalog while the Settings tab is saved) are never overwritten with stale values.
    /// </summary>
    public static async Task UpdateAsync(ISettingsRegistrationApi api, Action<OpdsSettings> change, CancellationToken ct = default) {
        var settings = await LoadAsync(api, ct);
        change(settings);
        await api.SaveAsync(settings, ct);
    }

    /// <summary>Adds the preset catalogs once; later calls do nothing.</summary>
    public void SeedPresets(IEnumerable<OpdsServer> presets) {
        if (PresetsSeeded) return;

        Servers.AddRange(presets);
        PresetsSeeded = true;
    }
}

/// <summary>One OPDS catalog with optional HTTP Basic credentials.</summary>
public sealed class OpdsServer {
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string Username { get; set; } = string.Empty;

    /// <summary>DPAPI-protected password (Base64); the plain password is never stored.</summary>
    public string ProtectedPassword { get; set; } = string.Empty;

    /// <summary>True for an absolute http or https address.</summary>
    public static bool IsValidUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
}
