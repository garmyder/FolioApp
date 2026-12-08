// Folio.Formats.Mobi/Kf8/Writing/Markup/TransformedDocument.cs

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>A link that still waits for the position of its target: the placeholder is at <see cref="Position"/> in the fragment.</summary>
internal readonly record struct LinkSite(int Position, string TargetPath, string? TargetAnchor);

/// <summary>
/// One XHTML document cut into a skeleton (everything except the content of the body) and a fragment (that content).
/// Offsets and lengths are in UTF-8 bytes; the fragment still holds placeholders where links point into other documents.
/// </summary>
/// <param name="InsertOffset">Where the fragment goes into the skeleton: the end of the opening body tag.</param>
/// <param name="Anchors">The byte offset inside the fragment of every element that can be linked to (by id, or by name).</param>
internal sealed record TransformedDocument(
    string Path,
    string Skeleton,
    int InsertOffset,
    string Fragment,
    string BodyAid,
    IReadOnlyDictionary<string, int> Anchors,
    IReadOnlyList<LinkSite> Links);
