// Folio.Formats.Mobi/Text/TextDecompressor.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Collections.Generic;
using System.IO;
using Folio.Formats.Mobi.Container;

namespace Folio.Formats.Mobi.Text;

/// <summary>Expands every text record into one contiguous byte stream.</summary>
internal static class TextDecompressor {
    public static byte[] Decompress(PalmDatabase database, MobiHeader header) {
        if (header.Encryption != 0)
            throw new MobiDrmException(header.Encryption);

        var huffman = header.Compression == MobiHeader.CompressionHuffCdic ? LoadHuffman(database, header) : null;

        using var output = new MemoryStream(Math.Max(header.TextLength, 0));
        var last = Math.Min(header.LastTextRecord, database.Count);

        for (var i = MobiHeader.FirstTextRecord; i < last; i++) {
            var record = database.Record(i);
            if (record.IsEmpty) continue;

            var text = TrimTrailingEntries(record.Span, header.ExtraDataFlags);

            switch (header.Compression) {
                case MobiHeader.CompressionNone:
                    output.Write(text);
                    break;
                case MobiHeader.CompressionPalmDoc:
                    output.Write(PalmDoc.Decompress(text));
                    break;
                case MobiHeader.CompressionHuffCdic:
                    output.Write(huffman!.Decompress(text));
                    break;
                default:
                    throw new MobiFormatException($"Unsupported compression type {header.Compression}.");
            }
        }

        // The stream may run past TextLength: in KF8 that field measures the main flow only, and the stylesheet flows follow it.
        if (output.Length == 0)
            throw new MobiFormatException("The book contains no readable text records.");

        return output.ToArray();
    }

    private static HuffCdicDecoder LoadHuffman(PalmDatabase database, MobiHeader header) {
        if (header.HuffOffset <= 0 || header.HuffCount < 1)
            throw new MobiFormatException("The book uses HUFF/CDIC compression but declares no HUFF records.");

        var huff = database.Record(header.HuffOffset);
        if (huff.IsEmpty)
            throw new MobiFormatException($"HUFF record {header.HuffOffset} is missing.");

        var cdics = new List<ReadOnlyMemory<byte>>();
        for (var i = 1; i < header.HuffCount; i++) {
            var record = database.Record(header.HuffOffset + i);
            if (record.IsEmpty) break;

            cdics.Add(record);
        }

        return new HuffCdicDecoder(huff.Span, cdics);
    }

    /// <summary>
    /// Strips the multibyte-overlap and index data that Kindle appends to each text record. The extra-data flags say
    /// which trailers are present; each is length-prefixed backwards from the end of the record.
    /// </summary>
    private static ReadOnlySpan<byte> TrimTrailingEntries(ReadOnlySpan<byte> record, int flags) {
        var size = record.Length;
        var trimmed = 0;

        for (var f = flags >> 1; f != 0; f >>= 1) {
            if ((f & 1) != 0)
                trimmed += TrailingEntrySize(record, size - trimmed);
        }

        if ((flags & 1) != 0) {
            var index = size - trimmed - 1;
            if (index >= 0 && index < size)
                trimmed += (record[index] & 0x3) + 1;
        }

        return trimmed >= size ? ReadOnlySpan<byte>.Empty : record[..(size - trimmed)];
    }

    // Reads the backwards variable-length integer that gives the length of a trailer.
    private static int TrailingEntrySize(ReadOnlySpan<byte> record, int end) {
        if (end <= 0 || end > record.Length) return 0;

        var bitPosition = 0;
        var result = 0;

        while (true) {
            var value = record[end - 1];
            result |= (value & 0x7F) << bitPosition;
            bitPosition += 7;
            end--;

            if ((value & 0x80) != 0 || bitPosition >= 28 || end == 0)
                return result;
        }
    }
}
