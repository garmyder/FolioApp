// src/UI/ViewModels/ReadingNodeVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.ViewModels;

/// <summary>
/// Represents a filter node for reading status (Read/Unread).
/// </summary>
public sealed partial class ReadingNodeVm : ObservableObject {
    /// <summary>
    /// Gets the unique code representing the reading state (e.g., "Read", "Unread").
    /// </summary>
    public string Code { get; }

    /// <summary>
    /// Gets the display text for the UI.
    /// </summary>
    public string DisplayName { get; }

    [ObservableProperty] private bool _isSelected;

    [ObservableProperty] private int _bookCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReadingNodeVm"/> class.
    /// </summary>
    public ReadingNodeVm(string code, string displayName, int bookCount) {
        Code = code;
        DisplayName = displayName;
        BookCount = bookCount;
    }

    /// <summary>
    /// Dynamically adjusts the book count by a given delta.
    /// </summary>
    public void UpdateBookCount(int delta) {
        BookCount = Math.Max(0, BookCount + delta);
    }
}
