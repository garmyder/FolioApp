// Folio.Formats.Mobi/Kf8/Writing/Markup/MarkupFlow.cs

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>A document in its place in the markup flow: skeleton, then fragment, with all offsets in UTF-8 bytes.</summary>
/// <param name="Start">Where the skeleton begins in the flow; the document runs up to the start of the next one.</param>
/// <param name="InsertOffset">Where the fragment would be inserted, counted from <paramref name="Start"/>.</param>
internal sealed record MarkupDocument(
    string Path,
    int Start,
    string Skeleton,
    int SkeletonLength,
    string Fragment,
    int FragmentLength,
    int InsertOffset,
    string BodyAid,
    IReadOnlyDictionary<string, int> Anchors);

/// <summary>The markup of the whole book: the documents in reading order and the bytes of the flow they make up.</summary>
internal sealed record MarkupFlow(IReadOnlyList<MarkupDocument> Documents, byte[] Bytes);
