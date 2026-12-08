// src/UI/Views/NewCollectionWindow.xaml.cs

using System.Windows;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

/// <summary>
/// Modal dialog for creating a new collection or editing an existing one.
/// Use <see cref="ShowDialogFor"/> as the single entry point; it returns the
/// resulting name/description only when the user confirmed.
/// </summary>
public partial class NewCollectionWindow {
    private readonly NewCollectionVm _vm;

    public NewCollectionWindow(NewCollectionVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;

        Loaded += (_, _) => NameTextBox.Focus();
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    /// <summary>
    /// Opens the dialog modally and returns the entered (name, description)
    /// when the user confirms, or <c>null</c> when cancelled.
    /// </summary>
    public static (string Name, string? Description)? ShowDialogFor(
        Window? owner, long? collectionId = null, string? initialName = null, string? initialDescription = null) {
        var vm = new NewCollectionVm(collectionId, initialName, initialDescription);
        var window = new NewCollectionWindow(vm) { Owner = owner };

        var confirmed = window.ShowDialog();

        return confirmed == true ? (vm.Name, vm.Description) : null;
    }
}
