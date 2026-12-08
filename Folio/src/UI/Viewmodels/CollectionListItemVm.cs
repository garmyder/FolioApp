// src/UI/ViewModels/CollectionListItemVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.ViewModels;

/// <summary>
/// Represents a single collection in the left-hand list of the Collections tab.
/// </summary>
public sealed partial class CollectionListItemVm : ObservableObject {
    public long CollectionId { get; }

    [ObservableProperty] private string _name;
    [ObservableProperty] private string? _description;
    [ObservableProperty] private int _bookCount;
    [ObservableProperty] private bool _isSelected;

    public CollectionListItemVm(long collectionId, string name, string? description, int bookCount) {
        CollectionId = collectionId;
        _name = name;
        _description = description;
        _bookCount = bookCount;
    }

    /// <summary>Adjusts the book count without a full re-query (e.g. after add/remove/delete).</summary>
    public void UpdateBookCount(int delta) => BookCount = Math.Max(0, BookCount + delta);
}
