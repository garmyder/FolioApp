// Folio.Formats.Mobi/Container/BigEndian.cs

using System;
using System.Buffers.Binary;

namespace Folio.Formats.Mobi.Container;

/// <summary>Bounds-safe big-endian readers: truncated optional sections read as zero instead of throwing.</summary>
internal static class BigEndian {
    public static ushort U16(ReadOnlySpan<byte> data, int offset) =>
        offset < 0 || (long)offset + 2 > data.Length ? (ushort)0 : BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    public static uint U32(ReadOnlySpan<byte> data, int offset) =>
        offset < 0 || (long)offset + 4 > data.Length ? 0u : BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Reads a 32-bit field as a non-negative int; larger values are clamped.</summary>
    public static int Int32(ReadOnlySpan<byte> data, int offset) => (int)Math.Min(U32(data, offset), int.MaxValue);
}
