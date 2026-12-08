// Folio.Formats.Mobi/Text/PalmDoc.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Collections.Generic;

namespace Folio.Formats.Mobi.Text;

/// <summary>
/// PalmDOC (LZ77) decompression of one text record:
/// 0x00 literal NUL, 0x01..0x08 copy the next N bytes, 0x09..0x7F literal byte,
/// 0x80..0xBF two-byte back-reference (11 bits distance, 3 bits length), 0xC0..0xFF a space plus the byte with bit 7 cleared.
/// </summary>
internal static class PalmDoc {
    public static byte[] Decompress(ReadOnlySpan<byte> input) {
        var output = new List<byte>(input.Length * 4);

        for (var i = 0; i < input.Length;) {
            var c = input[i++];

            if (c == 0x00 || c is >= 0x09 and <= 0x7F) {
                output.Add(c);
            } else if (c <= 0x08) {
                var count = Math.Min(c, input.Length - i);
                for (var j = 0; j < count; j++) output.Add(input[i + j]);
                i += count;
            } else if (c <= 0xBF) {
                if (i >= input.Length) break;

                var pair = (c << 8) | input[i++];
                var distance = (pair >> 3) & 0x07FF;
                var length = (pair & 0x0007) + 3;

                // A corrupt back-reference is skipped rather than abandoning the rest of the record.
                if (distance == 0 || distance > output.Count) continue;

                var start = output.Count - distance;
                for (var j = 0; j < length; j++) output.Add(output[start + j]);
            } else {
                output.Add((byte)' ');
                output.Add((byte)(c ^ 0x80));
            }
        }

        return output.ToArray();
    }
}
