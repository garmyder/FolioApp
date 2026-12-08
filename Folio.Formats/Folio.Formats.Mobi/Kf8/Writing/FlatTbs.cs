// Folio.Formats.Mobi/Kf8/Writing/FlatTbs.cs

using System.Buffers;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>A table-of-contents entry as a half-open range of the text stream: the entry runs up to the next one.</summary>
internal readonly record struct TocSpan(int Start, int End);

/// <summary>
/// The trailing byte sequence (TBS) of a text record for a flat table of contents (every entry on one level).
/// It tells the reader which entries overlap the record: the index of the first one, how many there are,
/// and whether a single entry covers the whole record. A record without any entry holds only the text after the last one.
/// </summary>
internal static class FlatTbs {
    public const int TextRecordSize = 4096;

    private const int Constant = 8;                 // the second value of every flat TBS
    private const int FlagAlwaysSet = 2;
    private const int FlagSeveralEntries = 4;
    private const int FlagSpansRecord = 1;

    /// <param name="spans">Entries in text order, each running up to the start of the next one.</param>
    /// <param name="recordIndex">Zero-based index of the text record.</param>
    public static byte[] Encode(IReadOnlyList<TocSpan> spans, int recordIndex) {
        var low = recordIndex * TextRecordSize;
        var high = low + TextRecordSize;

        var first = -1;
        var count = 0;
        for (var k = 0; k < spans.Count; k++) {
            if (spans[k].Start >= high || spans[k].End <= low) continue;

            if (first < 0) first = k;
            count++;
        }

        if (first < 0) return [0x81];               // only the size byte: a TBS of length 1

        var several = count > 1;
        var spansRecord = !several && spans[first].Start < low && spans[first].End > high;
        var head = (first << 3) | FlagAlwaysSet | (several ? FlagSeveralEntries : 0) | (spansRecord ? FlagSpansRecord : 0);

        var body = new ArrayBufferWriter<byte>(8);
        Vwi.Write(body, head);
        Vwi.Write(body, Constant);

        if (several) {
            // A raw byte, not a variable-width integer.
            if (count > byte.MaxValue)
                throw new InvalidOperationException($"{count} table-of-contents entries overlap one text record.");

            body.GetSpan(1)[0] = (byte)count;
            body.Advance(1);
        } else if (spansRecord) {
            Vwi.Write(body, 0);
        }

        // The closing size counts the whole sequence including itself.
        var size = body.WrittenCount + 1;
        while (body.WrittenCount + Vwi.Length(size) != size) size = body.WrittenCount + Vwi.Length(size);

        Vwi.Write(body, size);
        return body.WrittenSpan.ToArray();
    }
}
