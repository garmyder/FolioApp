// src/UI/ViewModels/AuthorRatingFilterItemVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>One toggle of the authors rating filter: shows or hides authors of a single rating state.</summary>
public sealed partial class AuthorRatingFilterItemVm(RatingEntry<AuthorRating> entry, Action onChanged)
    : ObservableObject {
    public RatingEntry<AuthorRating> Entry { get; } = entry;
    public string Label => Entry.Label;
    public string IconUri => Entry.IconUri;

    /// <summary>True while authors of this state are visible; all states start visible.</summary>
    [ObservableProperty] private bool _isChecked = true;

    partial void OnIsCheckedChanged(bool value) => onChanged();
}
