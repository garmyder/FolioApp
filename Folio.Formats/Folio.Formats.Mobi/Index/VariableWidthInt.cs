// Folio.Formats.Mobi/Index/VariableWidthInt.cs

namespace Folio.Formats.Mobi.Index;

/// <summary>The "forward" variable-width integer of MOBI indexes: 7 bits per byte, the last byte has its high bit set.</summary>
internal static class VariableWidthInt {
    /// <summary>
    /// Reads one value and returns it with the number of bytes it occupies. Running into the end of the data
    /// (the zero padding after the last item) ends the value, so padding decodes as empty items instead of failing.
    /// </summary>
    public static (int Value, int Length) Read(ReadOnlySpan<byte> data, int offset) {
        long value = 0;
        var length = 0;

        while (offset + length < data.Length) {
            var b = data[offset + length];
            length++;
            value = Math.Min((value << 7) | (uint)(b & 0x7F), int.MaxValue);
            if ((b & 0x80) != 0) break;
        }

        return ((int)value, length);
    }
}
