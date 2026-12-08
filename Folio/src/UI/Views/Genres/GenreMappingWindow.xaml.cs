// src/UI/Views/Genres/GenreMappingWindow.xaml.cs

using System.Windows;
using Folio.UI.ViewModels.Settings;

namespace Folio.UI.Views.Genres;

public partial class GenreMappingWindow {
    public GenreMappingWindow(GenreMappingSettingsVm vm) {
        InitializeComponent();
        DataContext = vm;

        // Load happens explicitly on window open — previously triggered automatically by
        // SettingsWindowVm.OnSelectedSectionChanged when this section became active.
        Loaded += async (_, _) => await vm.LoadAsync();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
