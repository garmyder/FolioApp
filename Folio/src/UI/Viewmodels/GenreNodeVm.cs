// src/UI/ViewModels/GenreNodeVm.cs

using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Folio.UI.ViewModels;

/// <summary>
/// Represents a single node in the hierarchical genre tree.
/// A node may have books tagged directly even when it also groups subgenres
/// (e.g. "Science Fiction" as both a parent and a directly-assigned genre),
/// so selectability is driven by book count rather than tree position.
/// </summary>
public sealed partial class GenreNodeVm : ObservableObject {
    public string Code { get; }
    public string DisplayName { get; }
    public long? ParentId { get; }

    /// <summary>True when this node has no parent (top-level grouping node).</summary>
    public bool IsRoot { get; }

    /// <summary>
    /// True when this node can be picked as an active filter: at least one book
    /// is tagged with it directly, regardless of whether it also has subgenres
    /// or sits at the root of the tree.
    /// </summary>
    public bool IsSelectable => BookCount > 0;

    [ObservableProperty] private int _bookCount;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isExpanded = true;

    /// <summary>
    /// Visibility flag driven by the "hide empty genres" filter.
    /// Managed externally by <see cref="ApplyVisibilityFilter"/>.
    /// </summary>
    [ObservableProperty] private bool _isVisible = true;

    public ObservableCollection<GenreNodeVm> Children { get; } = [];

    public GenreNodeVm(string code, string displayName, long? parentId, bool isRoot, int bookCount = 0) {
        Code = code;
        DisplayName = displayName;
        ParentId = parentId;
        IsRoot = isRoot;
        _bookCount = bookCount;
    }

    /// <summary>
    /// Recursively updates <see cref="IsVisible"/> based on book counts.
    /// A node is visible when it directly has books, or at least one descendant does.
    /// When <paramref name="hideEmpty"/> is false every node is shown.
    /// </summary>
    /// <returns>True if this node or any descendant should be visible.</returns>
    public bool ApplyVisibilityFilter(bool hideEmpty) {
        var anyChildVisible = false;
        foreach (var child in Children) {
            if (child.ApplyVisibilityFilter(hideEmpty))
                anyChildVisible = true;
        }

        IsVisible = !hideEmpty || BookCount > 0 || anyChildVisible;
        return IsVisible;
    }

    /// <summary>Updates the book count by a delta. Clamps to zero.</summary>
    public void UpdateBookCount(int delta) => BookCount = Math.Max(0, BookCount + delta);

    /// <summary>Copies this node's genre code to the clipboard for pasting into the metadata editor.</summary>
    [RelayCommand]
    private void CopyCode() => Clipboard.SetText(Code);
}
