// Folio.Formats.Mobi/Text/HuffCdicDecoder.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Text;

/// <summary>
/// Decoder for HUFF/CDIC compression. A HUFF record carries a 256-entry table indexed by the top byte of the next
/// 32 bits and a table of per-length code ranges used when the first table cannot resolve a symbol; CDIC records
/// contribute dictionary phrases, which may themselves be compressed and are then expanded recursively and cached.
/// Code ranges are 64-bit: a value that overflows 32 bits must stay above every possible code instead of wrapping.
/// </summary>
internal sealed class HuffCdicDecoder {
    // Well-formed files nest phrases only a level or two; anything deeper is corruption.
    private const int MaxDepth = 32;

    private readonly uint[] _codeLength = new uint[256];
    private readonly bool[] _terminal = new bool[256];
    private readonly ulong[] _maxCode = new ulong[256];
    private readonly ulong[] _minCodes = new ulong[33];
    private readonly ulong[] _maxCodes = new ulong[33];
    private readonly List<Phrase> _phrases = [];

    public HuffCdicDecoder(ReadOnlySpan<byte> huff, IReadOnlyList<ReadOnlyMemory<byte>> cdics) {
        if (huff.Length < 24 || !huff[..4].SequenceEqual("HUFF"u8))
            throw new MobiFormatException("The HUFF record is missing or malformed.");

        var table1 = Int32(huff, 8);
        var table2 = Int32(huff, 12);
        if ((long)table1 + 256 * 4 > huff.Length || (long)table2 + 64 * 4 > huff.Length)
            throw new MobiFormatException("The HUFF record tables are out of range.");

        for (var i = 0; i < 256; i++) {
            var value = U32(huff, table1 + i * 4);
            var codeLength = value & 0x1F;
            if (codeLength == 0)
                throw new MobiFormatException($"HUFF table entry {i} has a zero code length.");

            _codeLength[i] = codeLength;
            _terminal[i] = (value & 0x80) != 0;
            _maxCode[i] = (((ulong)(value >> 8) + 1) << (int)(32 - codeLength)) - 1;
        }

        // The second table holds 32 (min, max) pairs; pair i covers codes of length i + 1.
        // Slot 0 stays empty so the arrays can be indexed directly by code length.
        for (var i = 1; i <= 32; i++) {
            var min = U32(huff, table2 + (i - 1) * 8);
            var max = U32(huff, table2 + (i - 1) * 8 + 4);
            var shift = 32 - i;

            _minCodes[i] = (ulong)min << shift;
            _maxCodes[i] = (((ulong)max + 1) << shift) - 1;
        }

        foreach (var cdic in cdics)
            LoadCdic(cdic.Span);

        if (_phrases.Count == 0)
            throw new MobiFormatException("No CDIC dictionary entries were found.");
    }

    public byte[] Decompress(ReadOnlySpan<byte> record) => Unpack(record.ToArray(), 0);

    private void LoadCdic(ReadOnlySpan<byte> cdic) {
        if (cdic.Length < 16 || !cdic[..4].SequenceEqual("CDIC"u8))
            throw new MobiFormatException("A CDIC record is missing or malformed.");

        var total = Int32(cdic, 8);
        var bits = Int32(cdic, 12);
        if (bits > 16)
            throw new MobiFormatException($"A CDIC record declares an implausible index width ({bits} bits).");

        var count = Math.Max(0, Math.Min(1 << bits, total - _phrases.Count));
        for (var i = 0; i < count; i++) {
            if (16 + i * 2 + 2 > cdic.Length) break;

            var offset = U16(cdic, 16 + i * 2);
            if (16 + offset + 2 > cdic.Length) break;

            var lengthWord = U16(cdic, 16 + offset);
            var size = lengthWord & 0x7FFF;
            var start = 18 + offset;
            if (start + size > cdic.Length) break;

            _phrases.Add(new Phrase(cdic.Slice(start, size).ToArray(), (lengthWord & 0x8000) != 0));
        }
    }

    private byte[] Unpack(byte[] data, int depth) {
        if (depth > MaxDepth)
            throw new MobiFormatException("Dictionary phrases are nested too deeply (corrupt file?).");

        var bitsLeft = data.Length * 8;

        // Eight bytes of slack let the 64-bit window read past the final byte.
        var padded = new byte[data.Length + 8];
        data.CopyTo(padded, 0);

        var output = new List<byte>(data.Length * 4);
        var position = 0;
        var window = BinaryPrimitives.ReadUInt64BigEndian(padded);
        var shift = 32;

        while (true) {
            if (shift <= 0) {
                position += 4;
                if (position + 8 > padded.Length) break;

                window = BinaryPrimitives.ReadUInt64BigEndian(padded.AsSpan(position));
                shift += 32;
            }

            var code = (uint)(window >> shift);
            var index = code >> 24;
            var codeLength = _codeLength[index];
            var maxCode = _maxCode[index];

            if (!_terminal[index]) {
                while (codeLength < 32 && code < _minCodes[codeLength]) codeLength++;
                maxCode = _maxCodes[codeLength];
            }

            shift -= (int)codeLength;
            bitsLeft -= (int)codeLength;
            if (bitsLeft < 0) break;

            if (maxCode < code)
                throw new MobiFormatException($"Huffman code 0x{code:X8} falls outside every code range.");

            var phraseIndex = (int)((maxCode - code) >> (int)(32 - codeLength));
            if (phraseIndex < 0 || phraseIndex >= _phrases.Count)
                throw new MobiFormatException($"Dictionary index {phraseIndex} is out of range.");

            var phrase = _phrases[phraseIndex];
            if (!phrase.Expanded) {
                phrase.Data = Unpack(phrase.Data, depth + 1);
                phrase.Expanded = true;
            }

            output.AddRange(phrase.Data);
        }

        return output.ToArray();
    }

    private sealed class Phrase(byte[] data, bool expanded) {
        public byte[] Data { get; set; } = data;
        public bool Expanded { get; set; } = expanded;
    }
}
