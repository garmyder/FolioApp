// Folio.Plugins.Opds/OpdsPlugin.cs

using Folio.Contracts;
using Folio.PluginApi;
using Folio.Plugins.Opds.Download;

namespace Folio.Plugins.Opds;

/// <summary>OPDS client plugin: browses OPDS catalogs and downloads books into a configured folder.</summary>
public sealed class OpdsPlugin : IPlugin {
    private IPluginHostContext? _host;
    private BookDownloadService? _downloads;

    public string Id => "folio.opds";
    public string Name => "OPDS Catalogs";
    public Version Version => new(1, 0, 0);

    public Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;

        var downloads = _downloads = new BookDownloadService(host.Progress, host.Settings, message => host.Logger.Error(message));

        // One item for everything OPDS: the window has the Catalog and Settings tabs.
        host.Menu.AddMainMenuItem(new MenuItemDescriptor(
            "OPDS",
            _ => RunMenuActionAsync(host, () => OpdsWindow.ShowOrActivateAsync(host, downloads))));

        host.Logger.Info($"{Name} initialized.");
        return Task.CompletedTask;
    }

    public Task EnableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} enabled.");
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} disabled.");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() {
        _downloads?.Dispose();
        _host?.Logger.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }

    /// <summary>Runs a menu action; a failure is logged and shown to the user instead of vanishing silently.</summary>
    private static async Task RunMenuActionAsync(IPluginHostContext host, Func<Task> action) {
        try {
            await action();
        } catch (Exception ex) {
            host.Logger.Info($"OPDS menu action failed: {ex}");
            host.Dialogs.ShowMessage(host.MainWindow, "OPDS", Describe(ex), severity: DialogSeverity.Error);
        }
    }

    // The messages of the exception and all inner exceptions: for XAML errors the useful part is the inner one.
    private static string Describe(Exception ex) {
        var messages = new List<string>();
        for (Exception? current = ex; current is not null; current = current.InnerException)
            messages.Add(current.Message);

        return string.Join(Environment.NewLine, messages);
    }
}
