// src/UI/ViewModels/LanguageNodeVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.ViewModels;

/// <summary>
/// Represents a single language filter item with a book count indicator.
/// Selection is single-select: clicking again deselects (toggle).
/// </summary>
public sealed partial class LanguageNodeVm : ObservableObject {
    public string Code { get; }
    public string DisplayName { get; }

    [ObservableProperty] private int _bookCount;
    [ObservableProperty] private bool _isSelected;

    public LanguageNodeVm(string code, string displayName, int bookCount) {
        Code = code;
        DisplayName = displayName;
        _bookCount = bookCount;
    }

    /// <summary>
    /// Updates the book count. Called after delete/add operations.
    /// </summary>
    public void UpdateBookCount(int delta) => BookCount = Math.Max(0, BookCount + delta);
}
