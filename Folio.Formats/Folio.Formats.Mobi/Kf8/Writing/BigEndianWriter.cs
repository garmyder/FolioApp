// Folio.Formats.Mobi/Kf8/Writing/BigEndianWriter.cs

using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Builds a binary record: big-endian integers, raw bytes and zero padding.</summary>
internal sealed class BigEndianWriter {
    private readonly ArrayBufferWriter<byte> _buffer = new();

    public int Length => _buffer.WrittenCount;

    public BigEndianWriter U8(byte value) {
        _buffer.GetSpan(1)[0] = value;
        _buffer.Advance(1);
        return this;
    }

    public BigEndianWriter U16(int value) {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, ushort.MaxValue);

        BinaryPrimitives.WriteUInt16BigEndian(_buffer.GetSpan(2), (ushort)value);
        _buffer.Advance(2);
        return this;
    }

    public BigEndianWriter U32(uint value) {
        BinaryPrimitives.WriteUInt32BigEndian(_buffer.GetSpan(4), value);
        _buffer.Advance(4);
        return this;
    }

    public BigEndianWriter U32(int value) => U32(unchecked((uint)value));

    public BigEndianWriter Bytes(ReadOnlySpan<byte> bytes) {
        _buffer.Write(bytes);
        return this;
    }

    /// <summary>Writes an ASCII tag such as "INDX".</summary>
    public BigEndianWriter Ascii(string text) => Bytes(Encoding.ASCII.GetBytes(text));

    public BigEndianWriter Zeros(int count) {
        if (count <= 0) return this;

        var span = _buffer.GetSpan(count)[..count];
        span.Clear();
        _buffer.Advance(count);
        return this;
    }

    /// <summary>Appends zeros until the length is a multiple of <paramref name="alignment"/>.</summary>
    public BigEndianWriter PadTo(int alignment) {
        var rest = Length % alignment;
        return rest == 0 ? this : Zeros(alignment - rest);
    }

    /// <summary>Appends zeros until the record is exactly <paramref name="length"/> bytes long.</summary>
    public BigEndianWriter PadToLength(int length) {
        if (Length > length) throw new InvalidOperationException($"The record is {Length} bytes long, more than {length}.");

        return Zeros(length - Length);
    }

    public byte[] ToArray() => _buffer.WrittenSpan.ToArray();
}
