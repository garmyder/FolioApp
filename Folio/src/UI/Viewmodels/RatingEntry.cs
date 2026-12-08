// src/UI/ViewModels/RatingEntry.cs

namespace Folio.UI.ViewModels;

/// <summary>
/// Presentation of one level of a rating enum: label, icon, name opacity and sort key.
/// A null <see cref="Rating"/> means "not rated".
/// </summary>
public sealed record RatingEntry<TRating>(
    TRating? Rating, string Label, string IconUri, double NameOpacity, int SortKey)
    where TRating : struct, Enum {
    /// <summary>Filter code of the unrated state.</summary>
    public const string UnratedCode = "Unrated";

    /// <summary>
    /// Filter code: the rating name, or <see cref="UnratedCode"/>. Shared by filter nodes,
    /// live membership checks and query parameters.
    /// </summary>
    public string Code => Rating?.ToString() ?? UnratedCode;
}
