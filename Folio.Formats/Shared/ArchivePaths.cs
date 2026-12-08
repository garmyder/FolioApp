// Folio.Formats/Shared/ArchivePaths.cs

namespace Folio.Formats.Shared;

/// <summary>Path arithmetic for entries inside archives (always '/' separated).</summary>
internal static class ArchivePaths {
    /// <summary>
    /// Resolves an href relative to a document inside an archive into a normalized archive path:
    /// the fragment and query are dropped, percent-encoding is decoded and "." / ".." segments are applied.
    /// </summary>
    public static string Resolve(string documentPath, string href) => ResolveHref(documentPath, href).Path;

    /// <summary>
    /// Like <see cref="Resolve"/>, but also returns the decoded fragment (the part after '#'), or null when there is none.
    /// A link that consists of a fragment only points into the document itself.
    /// </summary>
    public static (string Path, string? Fragment) ResolveHref(string documentPath, string href) {
        var hash = href.IndexOf('#');
        var fragment = hash >= 0 ? Uri.UnescapeDataString(href[(hash + 1)..]) : null;

        var end = href.IndexOfAny(['#', '?']);
        var target = Uri.UnescapeDataString(end >= 0 ? href[..end] : href);

        return (
            target.Length == 0 ? documentPath : Normalize(documentPath, target),
            string.IsNullOrEmpty(fragment) ? null : fragment);
    }

    private static string Normalize(string documentPath, string target) {
        var slash = documentPath.LastIndexOf('/');
        var combined = target.StartsWith('/') ? target : (slash >= 0 ? documentPath[..slash] + "/" : string.Empty) + target;

        var parts = new List<string>();
        foreach (var segment in combined.Split('/')) {
            if (segment is "" or ".") continue;

            if (segment != "..") parts.Add(segment);
            else if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
        }

        return string.Join('/', parts);
    }
}
