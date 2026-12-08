// Folio.PluginHost/PluginLoadContext.cs

using System.Reflection;
using System.Runtime.Loader;

namespace Folio.PluginHost;

/// <summary>
/// Per-plugin load context providing dependency isolation. Contract assemblies are resolved from
/// the default (host) context to preserve type identity across the host/plugin boundary.
/// Not collectible: a plugin stays loaded, and its DLLs stay locked, until the process exits.
/// </summary>
public sealed class PluginLoadContext : AssemblyLoadContext {
    // Assemblies that MUST be shared with the host to preserve type identity
    // across the ALC boundary (IPlugin, IPluginHostContext, DTOs, the book content model, etc.).
    private static readonly HashSet<string> SharedAssemblyNames = new(StringComparer.OrdinalIgnoreCase) {
        "Folio.PluginApi",
        "Folio.Contracts",
        "Folio.Formats.Abstractions"
    };

    private readonly AssemblyDependencyResolver _resolver;

    public PluginLoadContext(string pluginMainAssemblyPath)
        : base(name: Path.GetFileNameWithoutExtension(pluginMainAssemblyPath), isCollectible: false) {
        _resolver = new AssemblyDependencyResolver(pluginMainAssemblyPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName) {
        // Fall through to the Default ALC for shared contract assemblies
        if (assemblyName.Name is not null && SharedAssemblyNames.Contains(assemblyName.Name))
            return null;

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is not null ? LoadFromAssemblyPath(path) : null;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName) {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is not null ? LoadUnmanagedDllFromPath(path) : 0;
    }
}
