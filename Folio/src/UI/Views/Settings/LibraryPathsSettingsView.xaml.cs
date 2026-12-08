// src/UI/Views/Settings/LibraryPathsSettingsView.xaml.cs

using System.Windows;
using System.Windows.Input;
using Folio.UI.ViewModels.Settings;

namespace Folio.UI.Views.Settings;

public partial class LibraryPathsSettingsView {
    public LibraryPathsSettingsView() {
        InitializeComponent();
    }

    private void BrowseButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        Execute(sender, row => row.BrowseCommand);

    private void ClearButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        Execute(sender, row => row.ClearCommand);

    private void BrowseDropboxButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        Execute(sender, row => row.BrowseDropboxCommand);

    private void ClearDropboxButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
        Execute(sender, row => row.ClearDropboxCommand);

    /// <summary>Runs the chosen command of the row the clicked button belongs to.</summary>
    private static void Execute(object sender, Func<LibraryImportRowVm, ICommand> command) {
        if (sender is FrameworkElement { DataContext: LibraryImportRowVm row })
            command(row).Execute(null);
    }
}
