// Folio.Plugins.FileOrganizer/Picker/PickerWindow.xaml.cs

using System.Windows;
using System.Windows.Input;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Apply;
using Folio.Plugins.FileOrganizer.Delete;

namespace Folio.Plugins.FileOrganizer.Picker;

public partial class PickerWindow {
    private const string DialogTitle = "File Organizer — Delete";

    private readonly PickerVm _vm;
    private readonly IDialogApi _dialogs;

    public PickerWindow(PickerVm vm, IDialogApi dialogs) {
        InitializeComponent();
        _vm = vm;
        _dialogs = dialogs;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }

    // Double-click is checked on Down, not Up — the standard WPF convention, and reliable
    // again now that the popup no longer shares any logic with the left mouse button.
    private void OnTileMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (e.ClickCount != 2) return;
        if (sender is not FrameworkElement { DataContext: PickerTileVm { IsFolder: true } tile }) return;

        _vm.NavigateIntoCommand.Execute(tile.Node);
    }

    // Right click is the sole, unambiguous trigger for showing the full name — deliberate
    // action, no conflict with selection or navigation.
    private void OnTileMouseRightButtonUp(object sender, MouseButtonEventArgs e) {
        if (sender is not FrameworkElement { DataContext: PickerTileVm tile }) return;
        tile.IsExpanded = true;
        e.Handled = true;
    }

    // Deletion is permanent, so it is always confirmed first; the confirmation stays in the
    // window (not the view model) to keep UI dialogs out of the testable logic.
    private async void OnDeleteClick(object sender, RoutedEventArgs e) {
        var bookCount = _vm.SelectedBookCount;
        if (bookCount == 0) return;

        var confirmed = _dialogs.Confirm(this, DialogTitle,
            $"Permanently delete {bookCount} book(s) and their files? This cannot be undone.",
            confirmText: "Delete", severity: DialogSeverity.Danger);
        if (!confirmed) return;

        try {
            ReportFailures(await _vm.DeleteSelectedAsync());
        } catch (Exception ex) {
            _dialogs.ShowMessage(this, DialogTitle, ex.Message, severity: DialogSeverity.Error);
        }
    }

    private void ReportFailures(IReadOnlyList<BookDeletionOutcome> outcomes) {
        var failures = outcomes.Where(o => o.Status == ApplyOutcomeStatus.Failed).ToList();
        if (failures.Count == 0) return;

        var details = string.Join(Environment.NewLine, failures.Take(10).Select(f => $"• {f.Book.Title}: {f.ErrorMessage}"));
        _dialogs.ShowMessage(this, DialogTitle,
            $"{failures.Count} book(s) could not be deleted:{Environment.NewLine}{details}",
            severity: DialogSeverity.Warning);
    }
}
