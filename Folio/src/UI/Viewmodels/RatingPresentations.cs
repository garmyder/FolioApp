// src/UI/ViewModels/RatingPresentations.cs

using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>
/// The rating presentation tables for authors and books, side by side.
/// Levels are listed best first; unrated is placed at the end of the spectrum.
/// </summary>
public static class RatingPresentations {
    /// <summary>Author ratings: colored author icons, poorer levels dim the author name.</summary>
    public static RatingPresentationSet<AuthorRating> Author { get; } = new(
        "pack://application:,,,/Assets/Author/", "author.png", -1, [
            new(AuthorRating.Excellent, "Excellent", "author_green.png", 5),
            new(AuthorRating.Interesting, "Interesting", "author_blue.png", 4),
            new(AuthorRating.Readable, "Readable", "author_magenta.png", 3),
            new(AuthorRating.Bland, "Bland", "author_orange.png", 1, 0.6),
            new(AuthorRating.Poor, "Poor", "author_red.png", 0, 0.45)
        ]);

    /// <summary>Book ratings: colored rating icons.</summary>
    public static RatingPresentationSet<BookRating> Book { get; } = new(
        "pack://application:,,,/Assets/Rating/", "gray_16.png", -1, [
            new(BookRating.Excellent, "Excellent", "green_16.png", 5),
            new(BookRating.Interesting, "Interesting", "blue_16.png", 4),
            new(BookRating.Readable, "Readable", "magenta_16.png", 3),
            new(BookRating.Bland, "Bland", "orange_16.png", 1),
            new(BookRating.Poor, "Poor", "red_16.png", 0)
        ]);
}
