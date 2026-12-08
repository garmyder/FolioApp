// src/Infrastructure/Modules/ModuleLoadContext.cs

using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace Folio.Infrastructure.Modules;

/// <summary>Non-collectible context of one module: isolates its own dependencies, shares the host's contract assemblies.</summary>
internal sealed class ModuleLoadContext(string entryAssemblyPath)
    : AssemblyLoadContext(Path.GetFileNameWithoutExtension(entryAssemblyPath), isCollectible: false) {
    // Contract assemblies must come from the host: a second copy would give the interfaces a different type identity.
    private static readonly HashSet<string> SharedAssemblies = ["Folio.Formats.Abstractions"];

    private readonly AssemblyDependencyResolver _resolver = new(entryAssemblyPath);

    protected override Assembly? Load(AssemblyName name) {
        // Returning null makes the runtime fall back to the host's default context.
        if (name.Name is not null && SharedAssemblies.Contains(name.Name)) return null;

        var path = _resolver.ResolveAssemblyToPath(name);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName) {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? nint.Zero : LoadUnmanagedDllFromPath(path);
    }
}
