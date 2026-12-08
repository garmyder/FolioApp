// src/UI/Views/CreateLibraryWindow.xaml.cs

using System.Windows;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

/// <summary>
/// Dialog for creating a new library: collects a name and resolves it to a file under
/// LibraryPaths.LibrariesFolder. Use ShowDialogFor as the single entry point.
/// </summary>
public partial class CreateLibraryWindow {
    private readonly CreateLibraryVm _vm;

    public CreateLibraryWindow(CreateLibraryVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => LibraryNameTextBox.Focus();
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    /// <summary>
    /// Opens the dialog and returns the full path of the library file to create
    /// when confirmed, or null when cancelled.
    /// </summary>
    public static string? ShowDialogFor(Window? owner) {
        var vm = new CreateLibraryVm();
        var dialog = new CreateLibraryWindow(vm) { Owner = owner };
        return dialog.ShowDialog() == true ? vm.ResultPath : null;
    }
}
