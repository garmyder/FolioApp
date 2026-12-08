// Folio.Formats.Mobi/Container/PalmDatabase.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Text;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Container;

/// <summary>A parsed Palm Database: the outer container of every MOBI-family file (.mobi, .azw, .azw3, .prc).</summary>
internal sealed class PalmDatabase {
    private const int HeaderSize = 78;

    private readonly ReadOnlyMemory<byte>[] _records;

    private PalmDatabase(string name, ReadOnlyMemory<byte>[] records) {
        Name = name;
        _records = records;
    }

    public string Name { get; }
    public int Count => _records.Length;

    /// <summary>Returns record i, or an empty memory when i is out of range: optional sections are often addressed past the end.</summary>
    public ReadOnlyMemory<byte> Record(int index) =>
        index >= 0 && index < _records.Length ? _records[index] : ReadOnlyMemory<byte>.Empty;

    /// <summary>A view of the records starting at the given index (the KF8 half of a dual-format file).</summary>
    public PalmDatabase Slice(int start) => new(Name, _records[start..]);

    public static PalmDatabase Parse(ReadOnlyMemory<byte> data) {
        var bytes = data.Span;
        if (bytes.Length < HeaderSize)
            throw new MobiFormatException($"The file is too small to be a MOBI container ({bytes.Length} bytes).");

        var count = U16(bytes, 76);
        if (count == 0)
            throw new MobiFormatException("The container holds no records.");
        if (HeaderSize + count * 8 > bytes.Length)
            throw new MobiFormatException($"The record index is truncated (claims {count} records).");

        var offsets = new int[count + 1];
        for (var i = 0; i < count; i++) {
            var offset = U32(bytes, HeaderSize + i * 8);
            if (offset > bytes.Length)
                throw new MobiFormatException($"Record {i} has an out-of-range offset ({offset}).");

            offsets[i] = (int)offset;
        }

        offsets[count] = bytes.Length;

        var records = new ReadOnlyMemory<byte>[count];
        for (var i = 0; i < count; i++)
            records[i] = data.Slice(offsets[i], Math.Max(0, offsets[i + 1] - offsets[i]));

        return new PalmDatabase(Encoding.Latin1.GetString(bytes[..32]).TrimEnd('\0'), records);
    }
}
