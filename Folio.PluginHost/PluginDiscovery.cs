// Folio.PluginHost/PluginDiscovery.cs

using System.Text.Json;

namespace Folio.PluginHost;

/// <summary>
/// Scans a plugins root folder for subfolders containing a valid plugin.json manifest.
/// Each subfolder is treated as one plugin; malformed or incompatible manifests are
/// skipped and reported via the returned list rather than throwing, so one bad plugin
/// does not prevent discovery of the others.
/// </summary>
public sealed class PluginDiscovery {
    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Scans every subfolder of <paramref name="pluginsRootPath"/>. Folders without a
    /// plugin.json are silently skipped (not a plugin folder at all), while folders that
    /// have one but fail to parse are reported as a <see cref="DiscoveredPlugin"/> failure.
    /// </summary>
    public IReadOnlyList<DiscoveredPlugin> Discover(string pluginsRootPath) {
        if (!Directory.Exists(pluginsRootPath))
            return [];

        return Directory.EnumerateDirectories(pluginsRootPath)
            .Where(dir => File.Exists(Path.Combine(dir, "plugin.json")))
            .Select(TryDiscoverOne)
            .ToList();
    }

    /// <summary>
    /// Re-reads and validates a single plugin folder's manifest. Used both by <see cref="Discover"/>
    /// for a full scan and directly by a reload flow that already knows the folder and just needs
    /// to pick up an updated manifest/assembly without re-scanning the whole plugins root.
    /// Unlike <see cref="Discover"/>, a missing plugin.json here is itself reported as a failure —
    /// a caller invoking this directly expects an answer about that specific folder, not silence.
    /// </summary>
    public DiscoveredPlugin TryDiscoverOne(string pluginFolder) {
        var manifestPath = Path.Combine(pluginFolder, "plugin.json");
        if (!File.Exists(manifestPath))
            return DiscoveredPlugin.Failure(pluginFolder, $"No plugin.json found in '{pluginFolder}'.");

        try {
            var json = File.ReadAllText(manifestPath);
            var manifest = JsonSerializer.Deserialize<PluginManifest>(json, JsonOptions)
                           ?? throw new InvalidOperationException("Manifest deserialized to null.");

            var assemblyPath = Path.Combine(pluginFolder, manifest.EntryAssembly);
            if (!File.Exists(assemblyPath))
                throw new FileNotFoundException($"Entry assembly '{manifest.EntryAssembly}' not found.");

            return DiscoveredPlugin.Success(manifest, assemblyPath, pluginFolder);
        } catch (Exception ex) {
            return DiscoveredPlugin.Failure(pluginFolder, ex.Message);
        }
    }
}

/// <summary>Outcome of parsing a single plugin folder — either a usable manifest or an error.</summary>
public sealed class DiscoveredPlugin {
    public bool IsValid { get; }
    public PluginManifest? Manifest { get; }
    public string? AssemblyPath { get; }
    public string? SourceFolder { get; }
    public string? Error { get; }

    private DiscoveredPlugin(bool isValid, PluginManifest? manifest, string? assemblyPath, string? sourceFolder, string? error) {
        IsValid = isValid;
        Manifest = manifest;
        AssemblyPath = assemblyPath;
        SourceFolder = sourceFolder;
        Error = error;
    }

    public static DiscoveredPlugin Success(PluginManifest manifest, string assemblyPath, string sourceFolder) =>
        new(true, manifest, assemblyPath, sourceFolder, null);

    public static DiscoveredPlugin Failure(string sourceFolder, string error) =>
        new(false, null, null, sourceFolder, error);
}
