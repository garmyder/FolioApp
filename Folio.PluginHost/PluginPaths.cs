// Folio.PluginHost/PluginPaths.cs

namespace Folio.PluginHost;

/// <summary>
/// Single source of truth for the plugins root folder location, shared by the startup
/// load sequence and any host-side service that needs to (re-)scan installed plugins.
/// </summary>
public static class PluginPaths {
    public static string RootFolder => Path.Combine(AppContext.BaseDirectory, "plugins");
}
