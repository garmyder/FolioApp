// Folio.Formats.Mobi/Kf8/Writing/CncxBuilder.cs

using System.Buffers;
using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Collects the strings that index entries refer to (labels, selectors) into CNCX records. Equal strings are stored once,
/// a string never spans two records, and a string is addressed as <c>recordNumber * 0x10000 + position</c>.
/// </summary>
internal sealed class CncxBuilder {
    private const int MaxRecordSize = 64512;
    private const int RecordSpan = 0x10000;

    private readonly Dictionary<string, int> _offsets = new(StringComparer.Ordinal);
    private readonly List<byte[]> _sealed = [];
    private readonly ArrayBufferWriter<byte> _current = new();

    /// <summary>Stores the string (unless it is already stored) and returns its address.</summary>
    public int Add(string text) {
        if (_offsets.TryGetValue(text, out var known)) return known;

        var bytes = Encoding.UTF8.GetBytes(text);
        var size = Vwi.Length(bytes.Length) + bytes.Length;

        if (_current.WrittenCount > 0 && _current.WrittenCount + size > MaxRecordSize) {
            _sealed.Add(Pad(_current.WrittenSpan));
            _current.ResetWrittenCount();
        }

        var offset = _sealed.Count * RecordSpan + _current.WrittenCount;
        Vwi.Write(_current, bytes.Length);
        _current.Write(bytes);

        _offsets[text] = offset;
        return offset;
    }

    /// <summary>The finished records, each padded to 4 bytes; a builder without strings yields one empty record.</summary>
    public IReadOnlyList<byte[]> Records =>
        _current.WrittenCount > 0 || _sealed.Count == 0 ? [.. _sealed, Pad(_current.WrittenSpan)] : _sealed;

    private static byte[] Pad(ReadOnlySpan<byte> data) {
        var record = new byte[data.Length + (4 - data.Length % 4) % 4];
        data.CopyTo(record);
        return record;
    }
}
