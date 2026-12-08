// src/UI/ViewModels/RatingNodeVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>
/// Represents a filter node for book ratings (one per rating level, plus "not rated").
/// </summary>
public sealed partial class RatingNodeVm : ObservableObject {
    /// <summary>Gets the filter code sent to the query (a rating name or "Unrated").</summary>
    public string Code { get; }

    /// <summary>Gets the human-readable level label.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the pack URI of the level icon.</summary>
    public string IconUri { get; }

    [ObservableProperty] private bool _isSelected;

    [ObservableProperty] private int _bookCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="RatingNodeVm"/> class from a presentation entry.
    /// </summary>
    public RatingNodeVm(RatingEntry<BookRating> entry, int bookCount) {
        Code = entry.Code;
        DisplayName = entry.Label;
        IconUri = entry.IconUri;
        BookCount = bookCount;
    }

    /// <summary>
    /// Dynamically adjusts the book count by a given delta.
    /// </summary>
    public void UpdateBookCount(int delta) {
        BookCount = Math.Max(0, BookCount + delta);
    }
}
