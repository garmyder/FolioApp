// Folio.Formats.Mobi/Container/ExthRecords.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Collections.Generic;
using System.Linq;
using Folio.Formats.Mobi.Text;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Container;

/// <summary>EXTH record types that carry bibliographic data.</summary>
internal static class ExthTag {
    public const uint Author = 100;
    public const uint Publisher = 101;
    public const uint Description = 103;
    public const uint Isbn = 104;
    public const uint Subject = 105;
    public const uint Published = 106;
    public const uint Rights = 109;
    public const uint Asin = 113;
    public const uint CoverOffset = 201;
    public const uint ThumbOffset = 202;
    public const uint UpdatedTitle = 503;

    // Series tags as used by the existing library scanner.
    public const uint SeriesName = 517;
    public const uint SeriesNumber = 518;
    public const uint Language = 524;
}

/// <summary>
/// The EXTH payloads keyed by type, kept as raw bytes because some types are text and others big-endian integers.
/// A type may repeat (multiple authors or subjects).
/// </summary>
internal sealed class ExthRecords {
    public static ExthRecords Empty { get; } = new(new Dictionary<uint, List<byte[]>>(), 0);

    private readonly Dictionary<uint, List<byte[]>> _values;
    private readonly int _codepage;

    private ExthRecords(Dictionary<uint, List<byte[]>> values, int codepage) {
        _values = values;
        _codepage = codepage;
    }

    public static ExthRecords Parse(ReadOnlySpan<byte> record0, int start, int codepage) {
        if ((long)start + 12 > record0.Length || !record0.Slice(start, 4).SequenceEqual("EXTH"u8))
            return Empty;

        var values = new Dictionary<uint, List<byte[]>>();
        var count = Int32(record0, start + 8);
        var position = start + 12;

        for (var i = 0; i < count; i++) {
            if ((long)position + 8 > record0.Length) break;

            var type = U32(record0, position);
            var size = Int32(record0, position + 4);
            if (size < 8 || (long)position + size > record0.Length) break;

            if (!values.TryGetValue(type, out var list))
                values[type] = list = [];

            list.Add(record0.Slice(position + 8, size - 8).ToArray());
            position += size;
        }

        return new ExthRecords(values, codepage);
    }

    /// <summary>The first value of the type as text, or null when absent or blank.</summary>
    public string? First(uint type) =>
        _values.TryGetValue(type, out var list) && list.Count > 0 ? NullIfBlank(Decode(list[0])) : null;

    /// <summary>Every non-blank value of the type as text.</summary>
    public IReadOnlyList<string> All(uint type) =>
        _values.TryGetValue(type, out var list)
            ? list.Select(Decode).Where(text => text.Length > 0).ToList()
            : [];

    /// <summary>Reads a 4-byte payload as a big-endian integer.</summary>
    public uint? Number(uint type) =>
        _values.TryGetValue(type, out var list) && list.Count > 0 && list[0].Length == 4 ? U32(list[0], 0) : null;

    private string Decode(byte[] value) => MobiText.Decode(value, _codepage).Trim('\0').Trim();

    private static string? NullIfBlank(string text) => text.Length == 0 ? null : text;
}
