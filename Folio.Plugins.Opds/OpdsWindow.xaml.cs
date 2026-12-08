// Folio.Plugins.Opds/OpdsWindow.xaml.cs

using System.ComponentModel;
using System.Windows;
using Folio.PluginApi;
using Folio.Plugins.Opds.Download;

namespace Folio.Plugins.Opds;

/// <summary>The non-modal plugin window. Only one exists at a time: opening it again brings it to the front.</summary>
public partial class OpdsWindow {
    private static OpdsWindow? _instance;

    private readonly OpdsWindowVm _vm;
    private readonly IDialogApi _dialogs;

    private OpdsWindow(IPluginHostContext host, BookDownloadService downloads) {
        InitializeComponent();

        _dialogs = host.Dialogs;
        _vm = new OpdsWindowVm(host.Settings, downloads, host.Catalog.FindExistingBooksAsync);
        DataContext = _vm;

        // An owned window stays above the main window and closes together with it.
        Owner = host.MainWindow;
        Closing += OnClosing;
        Closed += OnClosed;
        WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    /// <summary>Opens the window, or brings the already open one to the front.</summary>
    public static Task ShowOrActivateAsync(IPluginHostContext host, BookDownloadService downloads) {
        if (_instance is { } open) {
            if (open.WindowState == WindowState.Minimized)
                open.WindowState = WindowState.Normal;

            open.Activate();
            return Task.CompletedTask;
        }

        _instance = new OpdsWindow(host, downloads);
        _instance.Show();
        return _instance._vm.InitializeAsync();
    }

    // Unsaved settings are not lost silently.
    private void OnClosing(object? sender, CancelEventArgs e) {
        if (!_vm.Settings.IsDirty)
            return;

        var close = _dialogs.Confirm(
            this, "OPDS", "The settings have unsaved changes. Close anyway?", confirmText: "Close");

        if (!close)
            e.Cancel = true;
    }

    private void OnClosed(object? sender, EventArgs e) {
        _vm.Catalog.Shutdown();
        _instance = null;
    }

    // IsCancel (Esc) only clicks the button: for a window shown without ShowDialog it does not close it by itself.
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
