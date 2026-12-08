// Folio.Plugins.FileOrganizer/FileOrganizerPlugin.cs

using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Apply;
using Folio.Plugins.FileOrganizer.Delete;
using Folio.Plugins.FileOrganizer.Picker;
using Folio.Plugins.FileOrganizer.Preview;

namespace Folio.Plugins.FileOrganizer;

public sealed class FileOrganizerPlugin : IPlugin {
    private IPluginHostContext? _host;

    public string Id => "folio.file-organizer";
    public string Name => "File Organizer";
    public Version Version => new(1, 0, 0);

    public async Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;

        var previewService = new RenamingPreviewService(host.Organizer);
        var applyService = new RenamingApplyService(host);
        var deletionService = new BookDeletionService(host);
        var pickerTreeBuilder = new PickerTreeBuilder(host.Catalog, host.FileOrganizer);
        var pickerLauncher = new PickerLauncher(pickerTreeBuilder, deletionService, host.Dialogs);

        host.Menu.AddMainMenuItem(new MenuItemDescriptor(
            "File Organizer",
            async _ => {
                await FileOrganizerWindow.ShowAsync(host.MainWindow, pickerLauncher, previewService, applyService, host.Organizer);
            },
            RequiresLibrary: true));

        host.Logger.Info($"{Name} initialized.");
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
        _host?.Logger.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }
}
