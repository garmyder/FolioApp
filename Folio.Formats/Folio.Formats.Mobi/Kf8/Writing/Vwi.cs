// Folio.Formats.Mobi/Kf8/Writing/Vwi.cs

using System.Buffers;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Forward variable-width integers of the KF8 index sections and trailing byte sequences:
/// 7 bits per byte, most significant group first, and bit 7 marks the last byte.
/// </summary>
internal static class Vwi {
    /// <summary>The number of bytes <see cref="Write"/> needs for the value.</summary>
    public static int Length(int value) {
        ArgumentOutOfRangeException.ThrowIfNegative(value);

        var length = 1;
        for (var rest = value >> 7; rest != 0; rest >>= 7) length++;
        return length;
    }

    public static void Write(IBufferWriter<byte> output, int value) {
        var length = Length(value);
        var span = output.GetSpan(length);

        for (var i = length - 1; i >= 0; i--) {
            span[i] = (byte)(value & 0x7F);
            value >>= 7;
        }

        span[length - 1] |= 0x80;
        output.Advance(length);
    }

    public static byte[] Encode(int value) {
        var buffer = new ArrayBufferWriter<byte>(4);
        Write(buffer, value);
        return buffer.WrittenSpan.ToArray();
    }
}
