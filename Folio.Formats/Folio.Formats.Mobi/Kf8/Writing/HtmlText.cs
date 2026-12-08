// Folio.Formats.Mobi/Kf8/Writing/HtmlText.cs

using System.Net;
using System.Text.RegularExpressions;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Plain text of descriptions that are written as HTML.</summary>
internal static partial class HtmlText {
    /// <summary>Tags become spaces, entities are decoded and runs of whitespace collapse to one space.</summary>
    public static string ToPlain(string? html) =>
        string.IsNullOrWhiteSpace(html) ? string.Empty : Whitespace().Replace(WebUtility.HtmlDecode(Tags().Replace(html, " ")), " ").Trim();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
