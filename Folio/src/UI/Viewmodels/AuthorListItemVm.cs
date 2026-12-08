// src/UI/ViewModels/AuthorListItemVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>
/// Structured author identity with observable display name and book counter for the UI grid.
/// </summary>
public sealed partial class AuthorListItemVm : ObservableObject {
    public long AuthorId { get; }
    public string? FirstName { get; set; }
    public string LastName { get; set; }
    public string? MiddleName { get; set; }

    [ObservableProperty] private string _name;

    [ObservableProperty] private int _bookCount;

    /// <summary>Reader's rating of the author; null means not rated.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RatingIcon), nameof(RatingLabel), nameof(NameOpacity), nameof(RatingSortKey))]
    private AuthorRating? _rating;

    /// <summary>Numeric key used to sort authors by rating (best = highest).</summary>
    public int RatingSortKey => RatingPresentations.Author.For(Rating).SortKey;
    public string RatingIcon => RatingPresentations.Author.For(Rating).IconUri;
    public string RatingLabel => RatingPresentations.Author.For(Rating).Label;
    public double NameOpacity => RatingPresentations.Author.For(Rating).NameOpacity;

    /// <summary>Whether an import changed this author's book list in the current session (drives the highlight).</summary>
    [ObservableProperty] private bool _isNew;

    public AuthorListItemVm(
        long authorId, string? firstName, string lastName, string? middleName, int bookCount, bool isNew = false, AuthorRating? rating = null) {
        AuthorId = authorId;
        FirstName = firstName;
        LastName = lastName;
        MiddleName = middleName;
        _name = BuildFullName(firstName, lastName, middleName);
        _bookCount = bookCount;
        _isNew = isNew;
        _rating = rating;
    }

    private static string BuildFullName(string? firstName, string lastName, string? middleName) =>
        $"{lastName} {firstName}";
    // string.IsNullOrWhiteSpace(middleName)
    //     ? $"{lastName} {firstName}"
    //     : $"{lastName} {firstName} {middleName}";
}
