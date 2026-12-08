// Folio.Plugins.MetadataEditor/MetadataEditorPlugin.cs

using System;
using System.Threading;
using System.Threading.Tasks;
using Folio.PluginApi;

namespace Folio.Plugins.MetadataEditor;

public sealed class MetadataEditorPlugin : IPlugin {
    private IPluginHostContext? _host;

    public string Id => "folio.metadata-editor";
    public string Name => "Metadata Editor";
    public Version Version => new(1, 0, 0);

    public Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;
        _host.Logger.Info($"{Name} initialized.");

        host.Menu.AddBookContextMenuItem(new MenuItemDescriptor(
            "Edit Metadata",
            OnEditMetadataAsync));

        return Task.CompletedTask;
    }

    private async Task OnEditMetadataAsync(long[]? bookIds) {
        if (bookIds is not { Length: > 0 }) return;

        var saved = await MetadataEditorWindow.ShowForBooksAsync(_host!, bookIds);

        _host!.Logger.Info(saved ? "Metadata saved." : "Metadata edit cancelled.");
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
