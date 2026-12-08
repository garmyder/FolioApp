// src/UI/ViewModels/RatingLevel.cs

namespace Folio.UI.ViewModels;

/// <summary>
/// Declarative definition of one rated level, used to build a <see cref="RatingPresentationSet{TRating}"/>.
/// </summary>
public sealed record RatingLevel<TRating>(
    TRating Rating, string Label, string IconFile, int SortKey, double NameOpacity = 1.0)
    where TRating : struct, Enum;
