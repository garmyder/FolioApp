// src/UI/Views/LibraryNameWindow.xaml.cs

using System.Windows;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

/// <summary>
/// Dialog for creating or renaming a library: collects a name and resolves it to a library file path.
/// Use ShowDialogFor as the single entry point.
/// </summary>
public partial class LibraryNameWindow {
    private readonly LibraryNameVm _vm;

    public LibraryNameWindow(LibraryNameVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => {
            LibraryNameTextBox.Focus();
            LibraryNameTextBox.SelectAll();
        };
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    /// <summary>
    /// Opens the dialog and returns the full path of the target library file
    /// when confirmed, or null when cancelled.
    /// </summary>
    /// <param name="owner">Owner window.</param>
    /// <param name="currentPath">Path of the library being renamed, or null to create a new one.</param>
    public static string? ShowDialogFor(Window? owner, string? currentPath = null) {
        var vm = new LibraryNameVm(currentPath);
        var dialog = new LibraryNameWindow(vm) { Owner = owner };
        return dialog.ShowDialog() == true ? vm.ResultPath : null;
    }
}
