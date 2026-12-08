// Folio.UI/ViewModels/CollectionMenuItemViewModel.cs

using System.Windows.Input;

namespace Folio.UI.ViewModels;

public sealed class CollectionMenuItemVm {
    public long CollectionId { get; }
    public string Name { get; }

    /// <summary>
    /// Indicates whether the book is already in this collection.
    /// Maps to a Checkmark in the UI.
    /// </summary>
    public bool IsChecked { get; }

    public ICommand ToggleCommand { get; }

    public CollectionMenuItemVm(long collectionId, string name, bool isChecked, ICommand toggleCommand) {
        CollectionId = collectionId;
        Name = name;
        IsChecked = isChecked;
        ToggleCommand = toggleCommand;
    }
}
