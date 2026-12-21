// src/UI/Views/ImportWindow.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

public partial class ImportWindow {
    public ImportWindow(ImportWindowVm vm) {
        InitializeComponent();
        DataContext = vm;

        BuildColumnHeaderContextMenu(vm);
    }

    private void BuildColumnHeaderContextMenu(ImportWindowVm vm) {
        var menu = new ContextMenu();

        // LogColumns[i] must match DataGrid.Columns[i] order
        var columns = LogDataGrid.Columns;

        foreach (var (col, i) in vm.LogColumns.Select((c, i) => (c, i))) {
            var item = new MenuItem {
                Header = col.Header,
                IsCheckable = true,
                IsChecked = col.IsVisible,
            };

            item.Checked += (_, _) => col.IsVisible = true;
            item.Unchecked += (_, _) => col.IsVisible = false;

            // Sync ColumnVisibilityVm.IsVisible → DataGridColumn.Visibility
            col.PropertyChanged += (_, e) => {
                if (e.PropertyName != nameof(ColumnVisibilityVm.IsVisible)) return;

                if (i < columns.Count)
                    columns[i].Visibility = col.IsVisible
                        ? Visibility.Visible
                        : Visibility.Collapsed;

                item.IsChecked = col.IsVisible;
            };

            menu.Items.Add(item);
        }

        LogDataGrid.Loaded += (_, _) => ApplyContextMenu(LogDataGrid, menu);
    }

    private static void ApplyContextMenu(DataGrid grid, ContextMenu menu) {
        foreach (var header in FindVisualChildren<DataGridColumnHeader>(grid))
            header.ContextMenu = menu;
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++) {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in FindVisualChildren<T>(child))
                yield return nested;
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) {
        DialogResult = DataContext is ImportWindowVm { Phase: ImportPhase.Done };
        Close();
    }
}
