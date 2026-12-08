// Folio.Plugins.FileOrganizer/Picker/PickerLauncher.cs

using System.Windows;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Delete;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Default <see cref="IPickerLauncher"/> implementation, backed by the WPF picker window.
/// </summary>
/// <param name="treeBuilder"></param>
/// <param name="deletionService"></param>
/// <param name="dialogs"></param>
public sealed class PickerLauncher(IPickerTreeBuilder treeBuilder, IBookDeletionService deletionService, IDialogApi dialogs) : IPickerLauncher {
    public async Task<IReadOnlyList<PickerNode>?> PickAsync(Window owner, CancellationToken ct = default) {
        var vm = new PickerVm(treeBuilder, deletionService);
        await vm.LoadAsync(ct);

        var window = new PickerWindow(vm, dialogs) { Owner = owner };
        return window.ShowDialog() == true ? vm.GetSelectedNodes() : null;
    }
}
