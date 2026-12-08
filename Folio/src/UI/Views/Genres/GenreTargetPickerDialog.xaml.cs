// src/UI/Views/Genres/GenreTargetPickerDialog.xaml.cs

using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;
using Folio.UI.ViewModels;

namespace Folio.UI.Views.Genres;

public partial class GenreTargetPickerDialog {
    private readonly GenreTargetPickerVm _vm;
    private GenreTargetNodeVm? _selectedNode;

    private GenreTargetPickerDialog(IReadOnlyList<GenreDto> genres) {
        InitializeComponent();
        _vm = new GenreTargetPickerVm(genres);
        DataContext = _vm;
    }

    /// <summary>Shows the picker modally and returns the chosen genre, or null if cancelled.</summary>
    public static GenreDto? ShowDialogFor(Window owner, IReadOnlyList<GenreDto> genres) {
        var dialog = new GenreTargetPickerDialog(genres) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog._vm.SelectedGenre : null;
    }

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) =>
        _selectedNode = e.NewValue as GenreTargetNodeVm;

    private void SelectButton_Click(object sender, RoutedEventArgs e) => Confirm();

    // Routed MouseDoubleClick bubbles through every ancestor TreeViewItem in the visual tree —
    // marking it handled at the innermost (actually double-clicked) item stops it there.
    private void TreeViewItem_MouseDoubleClick(object sender, MouseButtonEventArgs e) {
        e.Handled = true;
        Confirm();
    }

    private void Confirm() {
        if (_selectedNode is null || DialogResult == true) return;
        _vm.SelectedGenre = _selectedNode.Source;
        DialogResult = true;
    }
}

/// <summary>Dialog-local view model: just the searchable tree, kept private to this dialog rather than a shared file.</summary>
internal sealed partial class GenreTargetPickerVm : ObservableObject {
    public ObservableCollection<GenreTargetNodeVm> Roots { get; }

    [ObservableProperty] private string _searchText = string.Empty;

    public GenreDto? SelectedGenre { get; set; }

    public GenreTargetPickerVm(IReadOnlyList<GenreDto> genres) =>
        Roots = new ObservableCollection<GenreTargetNodeVm>(GenreTargetTreeBuilder.Build(genres));

    partial void OnSearchTextChanged(string value) {
        foreach (var root in Roots)
            root.ApplyFilter(value);
    }
}
