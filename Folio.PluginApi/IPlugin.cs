// Folio.PluginApi/IPlugin.cs

namespace Folio.PluginApi;

/// <summary>
/// Contract every plugin must implement. Instantiated once per load,
/// disposed on unload to release event subscriptions and other resources
/// held across the AssemblyLoadContext boundary.
/// </summary>
public interface IPlugin : IAsyncDisposable {
    string Id { get; }
    string Name { get; }
    Version Version { get; }

    Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default);
    Task EnableAsync(CancellationToken ct = default);
    Task DisableAsync(CancellationToken ct = default);
}
