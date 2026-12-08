// Folio.Formats.Mobi/Kf8/Writing/Kf8Assembler.cs

using System.Security.Cryptography;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Lays a <see cref="Kf8Book"/> out into records and writes the PalmDB file.</summary>
internal static class Kf8Assembler {
    private const int NcxStartTag = 1;
    private const int NcxLengthTag = 2;

    /// <param name="uid">The unique id of the book; derived from the text when omitted.</param>
    /// <param name="timestamp">Creation and modification time (Unix seconds); the current time when omitted.</param>
    public static byte[] Assemble(Kf8Book book, uint? uid = null, uint? timestamp = null) {
        var text = book.Text.Span;
        var textRecords = TextRecords.Build(text, TocSpans(book.Ncx));

        // Record order: R0, text, an empty record, images (and thumbnail), FRAG, SKEL and NCX indexes with their CNCX,
        // then FDST, FLIS, FCIS, DATP and the end marker.
        List<byte[]> records = [[], .. textRecords, ServiceRecords.Empty];            // [0] is replaced by record 0 at the end

        int? firstImage = book.Images.Count > 0 ? records.Count : null;
        records.AddRange(book.Images);
        var hasThumbnail = book.CoverIndex is not null && book.Thumbnail is not null;
        if (hasThumbnail) records.Add(book.Thumbnail!);

        var fragment = records.Count;
        records.AddRange(IndexBuilder.Build(book.Fragments, IndexSchema.Fragment, book.FragmentCncx.Count));
        records.AddRange(book.FragmentCncx);

        var skeleton = records.Count;
        records.AddRange(IndexBuilder.Build(book.Skeleton, IndexSchema.Skeleton, 0));

        var ncx = records.Count;
        records.AddRange(IndexBuilder.Build(book.Ncx, IndexSchema.Ncx, book.NcxCncx.Count));
        records.AddRange(book.NcxCncx);

        var fdst = records.Count;
        records.Add(ServiceRecords.Fdst(book.FlowLengths));
        var flis = records.Count;
        records.Add(ServiceRecords.Flis);
        var fcis = records.Count;
        records.Add(ServiceRecords.Fcis(text.Length, book.FlowLengths.Count));
        var datp = records.Count;
        records.Add(ServiceRecords.Datp);
        records.Add(ServiceRecords.EndOfFile);

        var layout = new RecordLayout(textRecords.Count, firstImage, fdst, fcis, flis, datp, ncx, fragment, skeleton);
        records[0] = Record0Builder.Build(book.Metadata, layout, uid ?? DeriveUid(text), text.Length, book.FlowLengths.Count,
            book.Images.Count, book.CoverIndex, hasThumbnail);

        return PalmDbWriter.Write(book.Metadata.Title, records, timestamp ?? (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    /// <summary>The table of contents as text ranges: every entry has its start and length among its tags.</summary>
    private static List<TocSpan> TocSpans(IReadOnlyList<IndexRow> ncx) =>
        ncx.Select(entry => {
            var start = entry.Values[NcxStartTag][0];
            return new TocSpan(start, start + entry.Values[NcxLengthTag][0]);
        }).ToList();

    private static uint DeriveUid(ReadOnlySpan<byte> text) =>
        System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(SHA256.HashData(text));
}
