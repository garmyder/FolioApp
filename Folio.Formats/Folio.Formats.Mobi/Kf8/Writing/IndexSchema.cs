// Folio.Formats.Mobi/Kf8/Writing/IndexSchema.cs

using System.Numerics;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// One tag of an index: its number, how many values make a group and the mask of its bits in the control byte
/// (the control byte of an entry stores the number of groups of every tag in its bits).
/// </summary>
internal readonly record struct TagDefinition(int Tag, int ValuesPerGroup, int Mask) {
    public int Shift => BitOperations.TrailingZeroCount(Mask);
}

/// <summary>The tag layout (TAGX) of one of the three KF8 indexes.</summary>
internal sealed class IndexSchema {
    /// <summary>Skeleton index: fragment count (tag 1) and the text range of the skeleton (tag 6).</summary>
    public static readonly IndexSchema Skeleton = new([new(1, 1, 3), new(6, 2, 12)]);

    /// <summary>Fragment index: selector (2), file number (3), sequence number (4) and the text range of the fragment (6).</summary>
    public static readonly IndexSchema Fragment = new([new(2, 1, 1), new(3, 1, 2), new(4, 1, 4), new(6, 2, 8)]);

    /// <summary>Table of contents: start (1), length (2), label (3), depth (4) and target (6).</summary>
    public static readonly IndexSchema Ncx = new([new(1, 1, 1), new(2, 1, 2), new(3, 1, 4), new(4, 1, 8), new(6, 2, 16)]);

    private IndexSchema(TagDefinition[] tags) => Tags = tags;

    public IReadOnlyList<TagDefinition> Tags { get; }

    /// <summary>The TAGX block: signature, length, number of control bytes (1), the tags and the end marker.</summary>
    public byte[] BuildTagx() {
        var writer = new BigEndianWriter();
        writer.Ascii("TAGX").U32(12 + Tags.Count * 4 + 4).U32(1);

        foreach (var tag in Tags) writer.U8((byte)tag.Tag).U8((byte)tag.ValuesPerGroup).U8((byte)tag.Mask).U8(0);

        return writer.U8(0).U8(0).U8(0).U8(1).ToArray();
    }
}
