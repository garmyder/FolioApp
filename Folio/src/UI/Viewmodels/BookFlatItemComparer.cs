// src/UI/ViewModels/BookFlatItemComparer.cs

using System.Collections;

namespace Folio.UI.ViewModels;

/// <summary>
/// Sorts books within a grouped view: Author → Series → SeriesNumber → Title.
/// SeriesNumber is treated as numeric when possible.
/// </summary>
internal sealed class BookFlatItemComparer : IComparer {
    public static readonly BookFlatItemComparer Instance = new();

    private BookFlatItemComparer() {
    }

    public int Compare(object? x, object? y) {
        if (x is not BookDetailsVm a || y is not BookDetailsVm b) return 0;

        var authorCmp = string.Compare(a.AuthorName, b.AuthorName, StringComparison.OrdinalIgnoreCase);
        if (authorCmp != 0) return authorCmp;

        var seriesCmp = string.Compare(a.SeriesName, b.SeriesName, StringComparison.OrdinalIgnoreCase);
        if (seriesCmp != 0) return seriesCmp;

        var numA = TryParseNumber(a.SeriesNumber);
        var numB = TryParseNumber(b.SeriesNumber);

        if (!numA.HasValue || !numB.HasValue) return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);

        var numCmp = numA.Value.CompareTo(numB.Value);
        return numCmp != 0 ? numCmp : string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
    }

    private static int? TryParseNumber(string? value) =>
        int.TryParse(value, out var n) ? n : null;
}
