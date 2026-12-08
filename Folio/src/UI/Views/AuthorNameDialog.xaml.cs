// src/UI/Views/AuthorNameDialog.xaml.cs

using System.Windows;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

/// <summary>
/// Dialog for editing an author's structured name (first/last/middle).
/// Use ShowDialogFor as the single entry point.
/// </summary>
public partial class AuthorNameDialog {
    private readonly AuthorNameVm _vm;

    public AuthorNameDialog(AuthorNameVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => FirstNameTextBox.Focus();
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    /// <summary>
    /// Opens the dialog and returns the entered (firstName, lastName, middleName)
    /// when confirmed, or null when cancelled.
    /// </summary>
    public static (string FirstName, string LastName, string? MiddleName)? ShowDialogFor(
        Window? owner, string firstName, string lastName, string? middleName) {
        var vm = new AuthorNameVm(firstName, lastName, middleName);
        var dialog = new AuthorNameDialog(vm) { Owner = owner };
        return dialog.ShowDialog() == true ? (vm.FirstName, vm.LastName, vm.MiddleName) : null;
    }
}
