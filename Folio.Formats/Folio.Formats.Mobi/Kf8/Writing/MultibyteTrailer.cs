// Folio.Formats.Mobi/Kf8/Writing/MultibyteTrailer.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// The multibyte-overlap entry of a text record. A text record always holds exactly 4096 bytes of text, so a UTF-8
/// character may be cut by the record end; the bytes of its remainder (which also open the next record) are repeated here,
/// followed by one byte with their count. Without a cut character the entry is a single zero byte.
/// </summary>
internal static class MultibyteTrailer {
    public static byte[] Build(ReadOnlySpan<byte> text, int start, int end) {
        // A character is at most 4 bytes, so its lead byte is among the last 3 bytes of the record.
        for (var back = 1; back <= 3; back++) {
            var position = end - back;
            if (position < start) break;

            var lead = text[position];
            if ((lead & 0xC0) == 0x80) continue;                    // a continuation byte: look further back

            var expected = lead < 0x80 ? 1 : lead < 0xE0 ? 2 : lead < 0xF0 ? 3 : 4;
            var missing = expected - back;
            if (missing <= 0) break;

            var available = Math.Min(missing, text.Length - end);   // the text may end inside a broken character
            var trailer = new byte[available + 1];
            text.Slice(end, available).CopyTo(trailer);
            trailer[available] = (byte)available;
            return trailer;
        }

        return [0];
    }
}
