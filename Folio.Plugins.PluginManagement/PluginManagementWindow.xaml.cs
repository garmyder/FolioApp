// Folio.Plugins.PluginManagement/PluginManagementWindow.xaml.cs

using System.Windows;
using Folio.PluginApi;

namespace Folio.Plugins.PluginManagement;

public partial class PluginManagementWindow {
    public PluginManagementWindow(PluginManagementVm vm) {
        InitializeComponent();
        DataContext = vm;
        WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
