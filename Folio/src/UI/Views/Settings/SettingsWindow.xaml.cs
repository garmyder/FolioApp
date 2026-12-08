// src/UI/Views/Settings/SettingsWindow.xaml.cs

using System.Windows;
using Folio.UI.ViewModels.Settings;

namespace Folio.UI.Views.Settings;

public partial class SettingsWindow {
    public SettingsWindow(SettingsWindowVm vm) {
        InitializeComponent();
        DataContext = vm;

        // Wire VM's close action to WPF DialogResult — keeps VM free of Window references.
        vm.CloseDialog = result => {
            DialogResult = result;
            Close();
        };
    }
}
