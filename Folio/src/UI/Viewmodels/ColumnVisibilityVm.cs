// src/UI/ViewModels/ColumnVisibilityVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.ViewModels;

public partial class ColumnVisibilityVm(string header) : ObservableObject {
    public string Header { get; } = header;

    [ObservableProperty] private bool _isVisible = true;
}
