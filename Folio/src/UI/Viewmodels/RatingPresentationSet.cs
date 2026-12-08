// src/UI/ViewModels/RatingPresentationSet.cs

namespace Folio.UI.ViewModels;

/// <summary>
/// Single source of truth for how one kind of rating looks and sorts in the UI.
/// Menus, filters, grids and details panels all read from an instance of this set.
/// </summary>
public sealed class RatingPresentationSet<TRating> where TRating : struct, Enum {
    private readonly Dictionary<TRating, RatingEntry<TRating>> _byRating;

    /// <summary>Creates the set from the icon folder, the unrated look and the rated level definitions.</summary>
    public RatingPresentationSet(
        string iconFolder,
        string notRatedIconFile,
        int notRatedSortKey,
        IReadOnlyList<RatingLevel<TRating>> levels) {
        NotRated = new RatingEntry<TRating>(null, "Not Rated", iconFolder + notRatedIconFile, 1.0, notRatedSortKey);

        Levels = [
            .. levels.Select(l => new RatingEntry<TRating>(
                l.Rating, l.Label, iconFolder + l.IconFile, l.NameOpacity, l.SortKey))
        ];

        Spectrum = [.. Levels.Append(NotRated).OrderByDescending(e => e.SortKey)];
        _byRating = Levels.ToDictionary(e => e.Rating!.Value);
    }

    /// <summary>The unrated state: neutral icon, positioned by its own sort key.</summary>
    public RatingEntry<TRating> NotRated { get; }

    /// <summary>Rated levels in the order they were defined (best first) — the order used by rating menus.</summary>
    public IReadOnlyList<RatingEntry<TRating>> Levels { get; }

    /// <summary>All states including "not rated", best first by sort key — the order used by filters.</summary>
    public IReadOnlyList<RatingEntry<TRating>> Spectrum { get; }

    /// <summary>Returns the presentation for a rating, falling back to <see cref="NotRated"/>.</summary>
    public RatingEntry<TRating> For(TRating? rating) =>
        rating is { } value && _byRating.TryGetValue(value, out var entry) ? entry : NotRated;
}
