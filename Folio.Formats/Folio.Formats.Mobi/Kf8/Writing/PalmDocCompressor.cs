// Folio.Formats.Mobi/Kf8/Writing/PalmDocCompressor.cs

using System.Buffers;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// PalmDOC (LZ77) compression of one text record, the inverse of <see cref="Text.PalmDoc"/>:
/// a back-reference (3 to 10 bytes, distance up to 2047) takes two bytes, a space followed by 0x40..0x7F takes one byte,
/// bytes 0x00 and 0x09..0x7F are literals, and the rest (0x01..0x08, 0x80..0xFF) travel in length-prefixed runs of up to 8.
/// </summary>
internal static class PalmDocCompressor {
    private const int MinMatch = 3;
    private const int MaxMatch = 10;
    private const int Window = 2047;
    private const int MaxChain = 48;
    private const int HashSize = 1 << 12;

    public static byte[] Compress(ReadOnlySpan<byte> data) {
        var output = new ArrayBufferWriter<byte>(data.Length / 2 + 16);
        var literals = new byte[8];
        var literalCount = 0;

        // Hash chains over three-byte prefixes: head[hash] is the latest position, chain[position] the previous one.
        var head = new int[HashSize];
        Array.Fill(head, -1);
        var chain = new int[data.Length];

        for (var i = 0; i < data.Length;) {
            var (length, distance) = FindMatch(data, head, chain, i);

            if (length >= MinMatch) {
                FlushLiterals(output, literals, ref literalCount);
                var pair = 0x8000 | (distance << 3) | (length - MinMatch);
                WriteByte(output, (byte)(pair >> 8));
                WriteByte(output, (byte)pair);

                for (var k = 0; k < length; k++) Insert(data, head, chain, i + k);
                i += length;
                continue;
            }

            var value = data[i];
            if (value == 0x20 && i + 1 < data.Length && data[i + 1] is >= 0x40 and <= 0x7F) {
                FlushLiterals(output, literals, ref literalCount);
                WriteByte(output, (byte)(data[i + 1] ^ 0x80));
                Insert(data, head, chain, i);
                Insert(data, head, chain, i + 1);
                i += 2;
            } else if (value == 0 || value is >= 0x09 and <= 0x7F) {
                FlushLiterals(output, literals, ref literalCount);
                WriteByte(output, value);
                Insert(data, head, chain, i);
                i++;
            } else {
                literals[literalCount++] = value;
                if (literalCount == literals.Length) FlushLiterals(output, literals, ref literalCount);
                Insert(data, head, chain, i);
                i++;
            }
        }

        FlushLiterals(output, literals, ref literalCount);
        return output.WrittenSpan.ToArray();
    }

    private static (int Length, int Distance) FindMatch(ReadOnlySpan<byte> data, int[] head, int[] chain, int position) {
        if (position + MinMatch > data.Length) return (0, 0);

        var maxLength = Math.Min(MaxMatch, data.Length - position);
        var bestLength = 0;
        var bestDistance = 0;

        var candidate = head[Hash(data, position)];
        for (var steps = 0; candidate >= 0 && position - candidate <= Window && steps < MaxChain; steps++) {
            var length = 0;
            while (length < maxLength && data[candidate + length] == data[position + length]) length++;

            if (length > bestLength) {
                bestLength = length;
                bestDistance = position - candidate;
                if (length == maxLength) break;
            }

            candidate = chain[candidate];
        }

        return (bestLength, bestDistance);
    }

    private static void Insert(ReadOnlySpan<byte> data, int[] head, int[] chain, int position) {
        if (position + MinMatch > data.Length) return;

        var hash = Hash(data, position);
        chain[position] = head[hash];
        head[hash] = position;
    }

    private static int Hash(ReadOnlySpan<byte> data, int position) =>
        ((data[position] * 31 + data[position + 1]) * 31 + data[position + 2]) & (HashSize - 1);

    private static void FlushLiterals(IBufferWriter<byte> output, byte[] literals, ref int count) {
        if (count == 0) return;

        WriteByte(output, (byte)count);
        output.Write(literals.AsSpan(0, count));
        count = 0;
    }

    private static void WriteByte(IBufferWriter<byte> output, byte value) {
        output.GetSpan(1)[0] = value;
        output.Advance(1);
    }
}
