// src/Plugins/BookOpenRegistry.cs

using Folio.Contracts;
using Folio.PluginApi;

namespace Folio.Plugins;

/// <summary>
/// Host-wide registry of book-open handlers contributed by plugins. Each plugin gets a scoped facade that
/// tags its handlers with the plugin id, so RemoveForPlugin can drop them when a plugin is reset or
/// removed (e.g. during a library switch), leaving no handlers bound to a disposed instance.
/// </summary>
public sealed class BookOpenRegistry {
    private readonly Lock _gate = new();
    private readonly List<(string PluginId, IBookOpenHandler Handler)> _handlers = [];

    /// <summary>Creates the per-plugin <see cref="IBookOpenApi"/> facade for a plugin's host context.</summary>
    public IBookOpenApi CreateApiFor(string pluginId) => new ScopedApi(pluginId, this);

    /// <summary>Removes every handler previously registered by <paramref name="pluginId"/>.</summary>
    public void RemoveForPlugin(string pluginId) {
        lock (_gate) _handlers.RemoveAll(e => e.PluginId == pluginId);
    }

    /// <summary>Returns the first handler that can open the format, or null when none can.</summary>
    public IBookOpenHandler? Find(BookFormat format) {
        // Handlers are plugin code, so they are called outside the lock.
        IBookOpenHandler[] snapshot;
        lock (_gate) snapshot = [.. _handlers.Select(e => e.Handler)];

        return snapshot.FirstOrDefault(h => h.CanOpen(format));
    }

    private void Add(string pluginId, IBookOpenHandler handler) {
        lock (_gate) _handlers.Add((pluginId, handler));
    }

    private sealed class ScopedApi(string pluginId, BookOpenRegistry registry) : IBookOpenApi {
        public void RegisterHandler(IBookOpenHandler handler) => registry.Add(pluginId, handler);
    }
}
