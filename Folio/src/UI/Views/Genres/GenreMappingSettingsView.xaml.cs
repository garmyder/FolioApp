// src/UI/Views/Genres/GenreMappingSettingsView.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Folio.Contracts.DTOs;
using Folio.UI.ViewModels.Settings;

namespace Folio.UI.Views.Genres;

public partial class GenreMappingSettingsView {
    public GenreMappingSettingsView() => InitializeComponent();

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
        if (sender is not ComboBox { DataContext: GenreMappingRowVm row })
            return;

        var previousLanguage = e.RemovedItems.Count > 0 ? e.RemovedItems[0] as LanguageDto : null;
        var newLanguage = e.AddedItems.Count > 0 ? e.AddedItems[0] as LanguageDto : null;

        row.SwitchLanguage(previousLanguage, newLanguage);
    }

    private void AliasCheckBox_CheckedChanged(object sender, RoutedEventArgs e) {
        if (sender is not CheckBox { DataContext: GenreMappingRowVm row } checkBox)
            return;

        row.SetAliasMode(checkBox.IsChecked == true);
    }

    /// <summary>
    /// Uses PreviewMouseLeftButtonDown instead of Click — a Button's first click inside a
    /// DataGridTemplateColumn cell is otherwise consumed by the DataGrid's own cell-selection
    /// logic (the cell becomes "current" but the Click event never fires), requiring a second
    /// click before the button responds. Preview fires unconditionally on the first click.
    /// </summary>
    private void ChooseAliasTargetButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (sender is not FrameworkElement { DataContext: GenreMappingRowVm row })
            return;

        if (DataContext is not GenreMappingSettingsVm vm)
            return;

        var target = GenreTargetPickerDialog.ShowDialogFor(Window.GetWindow(this)!, vm.AvailableGenres);
        if (target is not null)
            row.SetAliasTarget(target);

        e.Handled = true;
    }

    /// <summary>See <see cref="ChooseAliasTargetButton_PreviewMouseLeftButtonDown"/> for why Preview is used here too.</summary>
    private void ClearRowButton_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (sender is not FrameworkElement { DataContext: GenreMappingRowVm row })
            return;

        row.ClearMapping();
        e.Handled = true;
    }
}
