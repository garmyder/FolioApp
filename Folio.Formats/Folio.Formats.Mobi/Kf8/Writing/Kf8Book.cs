// Folio.Formats.Mobi/Kf8/Writing/Kf8Book.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Everything a KF8 file is made of, ready to be laid out into records: the text with its indexes, the images and the metadata.
/// </summary>
internal sealed record Kf8Book {
    public required Kf8Metadata Metadata { get; init; }

    /// <summary>All flows one after another: the markup flow first, then the style sheet flow (if any).</summary>
    public required ReadOnlyMemory<byte> Text { get; init; }

    public required IReadOnlyList<int> FlowLengths { get; init; }

    public required IReadOnlyList<IndexRow> Skeleton { get; init; }
    public required IReadOnlyList<IndexRow> Fragments { get; init; }
    public required IReadOnlyList<IndexRow> Ncx { get; init; }

    /// <summary>The CNCX records the fragment entries refer to (selector strings).</summary>
    public required IReadOnlyList<byte[]> FragmentCncx { get; init; }

    /// <summary>The CNCX records the table-of-contents entries refer to (labels).</summary>
    public required IReadOnlyList<byte[]> NcxCncx { get; init; }

    /// <summary>The image records, in the order of their <c>kindle:embed</c> numbers.</summary>
    public IReadOnlyList<byte[]> Images { get; init; } = [];

    /// <summary>Zero-based index of the cover among <see cref="Images"/>, or null.</summary>
    public int? CoverIndex { get; init; }

    /// <summary>The cover thumbnail; null together with a cover index means the cover cannot be scaled and stands in for it.</summary>
    public byte[]? Thumbnail { get; init; }
}
