// Folio.Plugins.MetadataEditor/MetadataEditorWindow.xaml.cs

using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using Folio.PluginApi;

namespace Folio.Plugins.MetadataEditor;

public partial class MetadataEditorWindow {
    private readonly MetadataEditorVm _vm;

    public MetadataEditorWindow(MetadataEditorVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    /// <summary>
    /// Loads metadata for the given book(s) and shows the editor modally.
    /// Works uniformly for a single book or a multi-book selection.
    /// Sets Owner to active window to guarantee Win32 focus restoration upon closing.
    /// Returns true if the user saved changes.
    /// </summary>
    public static async Task<bool> ShowForBooksAsync(IPluginHostContext host, IReadOnlyList<long> bookIds) {
        var vm = new MetadataEditorVm(host, bookIds);
        await vm.LoadAsync();

        // Find the currently active window or fallback to MainWindow
        Window? activeWindow = null;
        if (Application.Current is not null) {
            foreach (Window win in Application.Current.Windows) {
                if (win.IsActive) {
                    activeWindow = win;
                    break;
                }
            }
            activeWindow ??= Application.Current.MainWindow;
        }

        var window = new MetadataEditorWindow(vm) {
            Owner = activeWindow
        };

        return window.ShowDialog() == true;
    }
}
