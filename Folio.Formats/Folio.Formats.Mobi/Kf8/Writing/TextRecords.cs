// Folio.Formats.Mobi/Kf8/Writing/TextRecords.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Cuts the text stream into records: PalmDOC data, the multibyte-overlap entry and the TBS, in that order.</summary>
internal static class TextRecords {
    /// <summary>The value of the "extra data flags" header field: bit 0 = multibyte overlap, bit 1 = TBS.</summary>
    public const int ExtraDataFlags = 3;

    public static IReadOnlyList<byte[]> Build(ReadOnlySpan<byte> text, IReadOnlyList<TocSpan> toc) {
        var records = new List<byte[]>((text.Length + FlatTbs.TextRecordSize - 1) / FlatTbs.TextRecordSize);

        for (int start = 0, index = 0; start < text.Length; start += FlatTbs.TextRecordSize, index++) {
            var end = Math.Min(start + FlatTbs.TextRecordSize, text.Length);

            var data = PalmDocCompressor.Compress(text[start..end]);
            var multibyte = MultibyteTrailer.Build(text, start, end);
            var tbs = FlatTbs.Encode(toc, index);

            var record = new byte[data.Length + multibyte.Length + tbs.Length];
            data.CopyTo(record, 0);
            multibyte.CopyTo(record, data.Length);
            tbs.CopyTo(record, data.Length + multibyte.Length);
            records.Add(record);
        }

        return records;
    }
}
