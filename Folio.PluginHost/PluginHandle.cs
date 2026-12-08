// Folio.PluginHost/PluginHandle.cs

namespace Folio.PluginHost;

/// <summary>
/// Represents a loaded plugin instance. Held by PluginManager and used to invoke lifecycle methods.
/// </summary>
public sealed class PluginHandle {
    public required string Id { get; init; }
    public required Folio.PluginApi.IPlugin Instance { get; init; }

    /// <summary>
    /// Folder the plugin was discovered in. Preserved so a lifecycle reset (e.g. after a
    /// library switch) can rebuild <c>IPluginHostContext</c> without re-scanning the plugins directory.
    /// </summary>
    public required string SourceFolder { get; init; }

    /// <summary>
    /// Concrete <see cref="Folio.PluginApi.IPlugin"/> implementation type, resolved once at load time.
    /// Lets <c>PluginManager.ResetInstanceAsync</c> create a fresh instance from the already-loaded assembly.
    /// </summary>
    public required Type PluginType { get; init; }
}
