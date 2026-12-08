// Folio.PluginHost/PluginManager.cs

using System.Runtime.CompilerServices;
using Folio.PluginApi;
using Microsoft.Extensions.Logging;

namespace Folio.PluginHost;

/// <summary>
/// Loads plugins into isolated <see cref="PluginLoadContext"/>s and tracks them for the lifetime
/// of the process. Plugins are never unloaded at runtime; a plugin that fails or is dropped
/// (e.g. during a library switch) is only disposed and forgotten.
/// </summary>
public sealed class PluginManager(ILogger<PluginManager> logger) {
    private static readonly Version HostApiVersion = typeof(IPlugin).Assembly.GetName().Version!;

    private readonly Dictionary<string, PluginHandle> _loaded = new();

    /// <summary>
    /// Snapshot of currently loaded plugin handles. Exposed for orchestrators (e.g. a
    /// library-switch reset cycle) that need to run lifecycle methods across every loaded
    /// plugin without reaching into PluginManager's internal dictionary. Returned as an
    /// array so callers can safely iterate even if this snapshot is taken mid-operation.
    /// </summary>
    public IReadOnlyCollection<PluginHandle> LoadedPlugins => _loaded.Values.ToArray();

    /// <summary>
    /// Loads a discovered plugin after checking its manifest's minHostApiVersion
    /// against the host's actual Folio.PluginApi version.
    /// </summary>
    public PluginLoadOutcome Load(DiscoveredPlugin discovered) {
        if (!discovered.IsValid)
            return PluginLoadOutcome.Failure(discovered.SourceFolder ?? "(unknown)", discovered.Error!);

        var manifest = discovered.Manifest!;

        if (!Version.TryParse(manifest.MinHostApiVersion, out var requiredVersion))
            return PluginLoadOutcome.Failure(manifest.Id, $"Invalid minHostApiVersion '{manifest.MinHostApiVersion}'.");

        if (requiredVersion > HostApiVersion)
            return PluginLoadOutcome.Failure(manifest.Id,
                $"Plugin requires PluginApi {requiredVersion}, host provides {HostApiVersion}.");

        try {
            var handle = Load(discovered.AssemblyPath!, discovered.SourceFolder!);
            return PluginLoadOutcome.Success(handle);
        } catch (Exception ex) {
            return PluginLoadOutcome.Failure(manifest.Id, ex.Message);
        }
    }

    /// <summary>Loads a plugin assembly directly, bypassing manifest/version checks.</summary>
    public PluginHandle Load(string assemblyPath) {
        var sourceFolder = Path.GetDirectoryName(assemblyPath)
                           ?? throw new ArgumentException($"Cannot determine source folder for '{assemblyPath}'.", nameof(assemblyPath));

        return Load(assemblyPath, sourceFolder);
    }

    private PluginHandle Load(string assemblyPath, string sourceFolder) {
        var context = new PluginLoadContext(assemblyPath);
        var (id, instance, type) = LoadPluginInstance(context, assemblyPath);

        var handle = new PluginHandle { Id = id, Instance = instance, PluginType = type, SourceFolder = sourceFolder };
        _loaded[id] = handle;
        return handle;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (string Id, IPlugin Instance, Type PluginType) LoadPluginInstance(PluginLoadContext context, string assemblyPath) {
        var assembly = context.LoadFromAssemblyPath(assemblyPath);

        var pluginType = assembly.GetTypes()
            .FirstOrDefault(t => typeof(IPlugin).IsAssignableFrom(t) && !t.IsAbstract);

        if (pluginType is null)
            throw new InvalidOperationException($"No IPlugin implementation found in '{assemblyPath}'.");

        var instance = (IPlugin)Activator.CreateInstance(pluginType)!;
        return (instance.Id, instance, pluginType);
    }

    /// <summary>
    /// Runs InitializeAsync + EnableAsync for an already-loaded plugin instance. Shared by the
    /// startup load sequence and any later re-activation (e.g. after a library switch). On failure,
    /// disposes and removes the instance, so a plugin that fails to (re)activate never lingers
    /// half-initialized.
    /// </summary>
    public async Task<PluginActivationOutcome> ActivateAsync(
        PluginHandle handle, IPluginHostContext hostContext, CancellationToken ct = default) {
        var pluginId = handle.Id;
        try {
            await handle.Instance.InitializeAsync(hostContext, ct);
            await handle.Instance.EnableAsync(ct);
            return PluginActivationOutcome.Success(pluginId);
        } catch (Exception ex) {
            await RemoveAsync(pluginId);
            return PluginActivationOutcome.Failure(pluginId, ex.Message);
        }
    }


    /// <summary>
    /// Replaces a loaded plugin's instance with a fresh one of the same type, without touching
    /// its AssemblyLoadContext — the assembly is already resident, so no disk I/O or ALC
    /// unload/reload is needed. Disposes the old instance first, honoring IAsyncDisposable's
    /// "done means done" contract, rather than re-initializing it in place.
    /// Caller must call <c>DisableAsync</c> on the old instance before invoking this.
    /// </summary>
    public async Task<PluginHandle> ResetInstanceAsync(string pluginId, CancellationToken ct = default) {
        if (!_loaded.TryGetValue(pluginId, out var oldHandle))
            throw new InvalidOperationException($"Plugin '{pluginId}' is not loaded.");

        await oldHandle.Instance.DisposeAsync();

        var freshInstance = (IPlugin)Activator.CreateInstance(oldHandle.PluginType)!;
        var newHandle = new PluginHandle {
            Id = oldHandle.Id,
            Instance = freshInstance,
            PluginType = oldHandle.PluginType,
            SourceFolder = oldHandle.SourceFolder
        };

        _loaded[pluginId] = newHandle;
        return newHandle;
    }

    /// <summary>
    /// Disposes a plugin instance and forgets it. The load context stays resident (plugins are
    /// never unloaded), so this is the only cleanup a failed or dropped plugin needs.
    /// </summary>
    public async Task RemoveAsync(string pluginId) {
        if (!_loaded.Remove(pluginId, out var handle))
            return;

        try {
            await handle.Instance.DisposeAsync();
        } catch (Exception ex) {
            logger.LogWarning(ex, "Plugin '{PluginId}' threw during DisposeAsync; removing it anyway", pluginId);
        }
    }
}

/// <summary>Outcome of attempting to load a single discovered plugin.</summary>
public sealed class PluginLoadOutcome {
    public bool IsSuccess { get; }
    public PluginHandle? Handle { get; }
    public string? PluginId { get; }
    public string? Error { get; }

    private PluginLoadOutcome(bool isSuccess, PluginHandle? handle, string? pluginId, string? error) {
        IsSuccess = isSuccess;
        Handle = handle;
        PluginId = pluginId;
        Error = error;
    }

    public static PluginLoadOutcome Success(PluginHandle handle) =>
        new(true, handle, handle.Id, null);

    public static PluginLoadOutcome Failure(string pluginId, string error) =>
        new(false, null, pluginId, error);
}

/// <summary>Outcome of activating (Initialize + Enable) a single already-loaded plugin instance.</summary>
public sealed class PluginActivationOutcome {
    public bool IsSuccess { get; }
    public string PluginId { get; }
    public string? Error { get; }

    private PluginActivationOutcome(bool isSuccess, string pluginId, string? error) {
        IsSuccess = isSuccess;
        PluginId = pluginId;
        Error = error;
    }

    public static PluginActivationOutcome Success(string pluginId) => new(true, pluginId, null);
    public static PluginActivationOutcome Failure(string pluginId, string error) => new(false, pluginId, error);
}
