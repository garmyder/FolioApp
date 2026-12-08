// Folio.Plugins.Opds/Feed/OpdsFormats.cs

using System.Diagnostics.CodeAnalysis;

namespace Folio.Plugins.Opds.Feed;

/// <summary>A downloadable book format: a short code ("fb2") and the extension of the saved file (".fb2.zip").</summary>
public sealed record OpdsFormat(string Code, string Extension);

/// <summary>Maps the MIME types of OPDS acquisition links to the formats Folio can import.</summary>
public static class OpdsFormats {
    private static readonly Dictionary<string, OpdsFormat> ByMimeType = new(StringComparer.OrdinalIgnoreCase) {
        ["application/fb2+zip"] = new("fb2", ".fb2.zip"),
        ["application/x-fb2+zip"] = new("fb2", ".fb2.zip"),
        ["application/fb2"] = new("fb2", ".fb2"),
        ["application/epub+zip"] = new("epub", ".epub"),
        ["application/epub"] = new("epub", ".epub"),
        ["application/x-mobipocket-ebook"] = new("mobi", ".mobi"),
        ["application/x-mobi8-ebook"] = new("azw3", ".azw3"),
        ["application/pdf"] = new("pdf", ".pdf")
    };

    // Best first. Formats that are not listed come last, in the catalog's own order.
    private static readonly string[] Preference = ["fb2", "epub", "azw3", "mobi", "pdf"];

    /// <summary>
    /// Returns the format of a MIME type (parameters such as "; charset" are ignored).
    /// False for formats Folio cannot import (html, txt, rtf, ...) and for non-book links.
    /// </summary>
    public static bool TryGet(string? mimeType, [NotNullWhen(true)] out OpdsFormat? format) {
        format = null;
        return !string.IsNullOrWhiteSpace(mimeType)
            && ByMimeType.TryGetValue(mimeType.Split(';')[0].Trim(), out format);
    }

    /// <summary>The download to offer by default: the most preferred format among those the book is available in.</summary>
    public static OpdsDownload? PickPreferred(IReadOnlyList<OpdsDownload> downloads) =>
        downloads.OrderBy(d => Rank(d.Format.Code)).FirstOrDefault();

    private static int Rank(string code) {
        var index = Array.IndexOf(Preference, code);
        return index < 0 ? int.MaxValue : index;
    }
}
