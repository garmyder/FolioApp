// src/Plugins/PluginMenuRegistry.cs

using Folio.PluginApi;

namespace Folio.Plugins;

/// <summary>
/// Host-wide registry of menu items contributed by plugins.
/// Serves as the data source consumed by the UI when building menus, and as the factory
/// for per-plugin <see cref="IMenuRegistrationApi"/> facades (write side) — each facade
/// tags every item it registers with its owning plugin's id, so <see cref="RemoveForPlugin"/>
/// can cleanly undo a single plugin's contributions during a lifecycle reset (e.g. a
/// library switch) without any change to IPlugin or IPluginHostContext.
/// Registered as a singleton so every plugin instance shares the same registry.
/// </summary>
public sealed class PluginMenuRegistry {
    private readonly List<(string PluginId, MenuItemDescriptor Item)> _mainMenuItems = [];
    private readonly List<(string PluginId, MenuItemDescriptor Item)> _bookContextMenuItems = [];
    private readonly List<(string PluginId, MenuItemDescriptor Item)> _authorContextMenuItems = [];

    /// <summary>Raised after main-menu contributions change (a plugin registered or removed its items).</summary>
    public event Action? MainMenuChanged;

    public IReadOnlyList<MenuItemDescriptor> MainMenuItems => _mainMenuItems.Select(e => e.Item).ToList();
    public IReadOnlyList<MenuItemDescriptor> BookContextMenuItems => _bookContextMenuItems.Select(e => e.Item).ToList();
    public IReadOnlyList<MenuItemDescriptor> AuthorContextMenuItems => _authorContextMenuItems.Select(e => e.Item).ToList();

    /// <summary>Creates the per-plugin <see cref="IMenuRegistrationApi"/> facade for a plugin's host context.</summary>
    public IMenuRegistrationApi CreateApiFor(string pluginId) => new ScopedApi(pluginId, this);

    /// <summary>Removes every menu item previously registered by <paramref name="pluginId"/>.</summary>
    public void RemoveForPlugin(string pluginId) {
        var removedMain = _mainMenuItems.RemoveAll(e => e.PluginId == pluginId) > 0;
        _bookContextMenuItems.RemoveAll(e => e.PluginId == pluginId);
        _authorContextMenuItems.RemoveAll(e => e.PluginId == pluginId);

        if (removedMain) MainMenuChanged?.Invoke();
    }

    private void AddMainMenuItem(string pluginId, MenuItemDescriptor descriptor) {
        _mainMenuItems.Add((pluginId, descriptor));
        MainMenuChanged?.Invoke();
    }
    private void AddBookContextMenuItem(string pluginId, MenuItemDescriptor descriptor) => _bookContextMenuItems.Add((pluginId, descriptor));
    private void AddAuthorContextMenuItem(string pluginId, MenuItemDescriptor descriptor) => _authorContextMenuItems.Add((pluginId, descriptor));

    /// <summary>Per-plugin view of the registry — the only object a plugin instance actually receives.</summary>
    private sealed class ScopedApi(string pluginId, PluginMenuRegistry registry) : IMenuRegistrationApi {
        public void AddMainMenuItem(MenuItemDescriptor descriptor) => registry.AddMainMenuItem(pluginId, descriptor);
        public void AddBookContextMenuItem(MenuItemDescriptor descriptor) => registry.AddBookContextMenuItem(pluginId, descriptor);
        public void AddAuthorContextMenuItem(MenuItemDescriptor descriptor) => registry.AddAuthorContextMenuItem(pluginId, descriptor);
    }
}
