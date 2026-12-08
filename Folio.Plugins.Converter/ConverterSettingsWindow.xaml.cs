// Folio.Plugins.Converter/ConverterSettingsWindow.xaml.cs

using System.Windows.Controls;
using System.Windows.Input;
using Folio.PluginApi;

namespace Folio.Plugins.Converter;

public partial class ConverterSettingsWindow {
    private readonly ConverterSettingsVm _vm;

    public ConverterSettingsWindow(ConverterSettingsVm vm) {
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
    /// Selects the row on any mouse press inside it (arrow, text boxes, buttons),
    /// so Duplicate/Remove always act on the row being edited.
    /// </summary>
    private void OnItemPreviewMouseDown(object sender, MouseButtonEventArgs e) {
        if (sender is ListBoxItem item)
            item.IsSelected = true;
    }

    public static async Task ShowAsync(IPluginHostContext host) {
        var vm = new ConverterSettingsVm(host.Settings, host.Formats, host.Organizer);
        await vm.LoadAsync();

        var window = new ConverterSettingsWindow(vm) { Owner = host.MainWindow };
        if (window.ShowDialog() == true)
            host.Logger.Info("Converter settings saved");
    }
}
