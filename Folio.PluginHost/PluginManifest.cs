// Folio.PluginHost/PluginManifest.cs

namespace Folio.PluginHost;

/// <summary>
/// Deserialized contents of a plugin's plugin.json manifest file.
/// </summary>
public sealed class PluginManifest {
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Version { get; init; }
    public required string EntryAssembly { get; init; }
    public required string MinHostApiVersion { get; init; }
}
