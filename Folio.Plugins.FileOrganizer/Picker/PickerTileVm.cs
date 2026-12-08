// Folio.Plugins.FileOrganizer/Picker/PickerTileVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Bindable tile for one node in the picker's current folder view. Selection state is
/// delegated to the owning <see cref="PickerVm"/> basket, not stored locally, so it
/// survives navigating away from and back to this folder.
/// </summary>
public sealed partial class PickerTileVm : ObservableObject {
    public PickerNode Node { get; }
    public string DisplayName => Node.Name;
    public bool IsFolder => Node is PickerFolderNode;

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isExpanded;

    private readonly Action<PickerNode, bool> _onSelectionChanged;

    public PickerTileVm(PickerNode node, bool isSelected, Action<PickerNode, bool> onSelectionChanged) {
        Node = node;
        _isSelected = isSelected;
        _onSelectionChanged = onSelectionChanged;
    }

    partial void OnIsSelectedChanged(bool value) => _onSelectionChanged(Node, value);

// Folio.Plugins.FileOrganizer/Picker/PickerTileVm.cs — додати:

    /// <summary>
    /// The book's real title, shown as a tooltip since on-disk file names are often cryptic.
    /// Null for folder tiles, which have no single associated book.
    /// </summary>
    public string? TooltipText => Node is PickerFileNode file ? file.Book.Title : null;
}
