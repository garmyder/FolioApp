// Folio.Plugins.PluginManagement/PluginManagementPlugin.cs

using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Folio.PluginApi;

namespace Folio.Plugins.PluginManagement;

public sealed class PluginManagementPlugin : IPlugin {
    private IPluginHostContext? _host;
    private PluginManagementWindow? _window;

    public string Id => "folio.plugin-management";
    public string Name => "Plugin Management";
    public Version Version => new(1, 0, 0);

    public Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;
        _host.Logger.Info($"{Name} initialized.");

        host.Menu.AddMainMenuItem(new MenuItemDescriptor(
            "Manage Plugins",
            _ => OnManagePluginsAsync()));

        return Task.CompletedTask;
    }

    /// <summary>
    /// Opens the management tool modally. Modality with Owner set to the active window is
    /// what actually prevents a second copy: the owner is disabled for the duration of
    /// ShowDialog, so the menu item that launched this can't be invoked again. The null
    /// check below is a cheap secondary guard in case this is ever reachable another way.
    /// </summary>
    private Task OnManagePluginsAsync() {
        if (_window is { IsLoaded: true }) {
            _window.Activate();
            return Task.CompletedTask;
        }

        var vm = new PluginManagementVm(_host!, Id);
        _window = new PluginManagementWindow(vm) { Owner = FindActiveWindow() };
        _window.Closed += (_, _) => _window = null;
        _window.ShowDialog();

        return Task.CompletedTask;
    }

    /// <summary>Mirrors the active-window lookup used by MetadataEditorWindow.ShowForBooksAsync.</summary>
    private static Window? FindActiveWindow() {
        if (Application.Current is null) return null;

        foreach (Window win in Application.Current.Windows) {
            if (win.IsActive) return win;
        }

        return Application.Current.MainWindow;
    }

    public Task EnableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} enabled.");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Closes any open management window before the plugin is torn down — an open WPF
    /// window is a live reference into this plugin's assembly and would otherwise block
    /// the AssemblyLoadContext from becoming collectible.
    /// </summary>
    public Task DisableAsync(CancellationToken ct = default) {
        _window?.Close();
        _window = null;
        _host?.Logger.Info($"{Name} disabled.");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() {
        _host?.Logger.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }
}