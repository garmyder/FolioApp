// Folio.Formats.Mobi/Index/IndexReader.cs

using System.Numerics;
using Folio.Formats.Mobi.Container;
using Folio.Formats.Mobi.Text;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Index;

/// <summary>
/// Reads a MOBI index: a header record (INDX + TAGX), the data records that follow it and the string records (CNCX) after those.
/// </summary>
internal static class IndexReader {
    // Header record offsets.
    private const int HeaderLengthOffset = 0x04;
    private const int EntriesStartOffset = 0x14; // the IDXT section of a data record
    private const int RecordCountOffset = 0x18;  // data records that follow (header record) / entries in this record (data record)
    private const int StringRecordCountOffset = 0x34;

    /// <summary>One TAGX row: which tag a control-byte bit group announces and how many values it brings.</summary>
    private readonly record struct TagSpec(int Tag, int ValuesPerEntry, int Mask, bool EndsControlByte);

    /// <summary>Reads the index whose header record is <paramref name="firstRecord"/>; an absent index reads as empty.</summary>
    public static IndexTable Read(PalmDatabase database, int firstRecord, int codepage) {
        var header = database.Record(firstRecord).Span;
        if (firstRecord <= 0 || !IsIndx(header)) return IndexTable.Empty;

        var dataRecords = Int32(header, RecordCountOffset);
        var (controlBytes, tags) = ReadTagTable(header[Int32(header, HeaderLengthOffset)..]);
        var strings = ReadStrings(database, firstRecord + dataRecords + 1, Int32(header, StringRecordCountOffset), codepage);

        var entries = new List<IndexEntry>();
        for (var i = 1; i <= dataRecords; i++) {
            var record = database.Record(firstRecord + i).Span;
            if (!IsIndx(record))
                throw new MobiFormatException($"Index record {firstRecord + i} is damaged.");

            ReadEntries(record, controlBytes, tags, codepage, entries);
        }

        return new IndexTable(entries, strings);
    }

    private static bool IsIndx(ReadOnlySpan<byte> record) => record.Length >= 4 && record[..4].SequenceEqual("INDX"u8);

    private static (int ControlBytes, List<TagSpec> Tags) ReadTagTable(ReadOnlySpan<byte> section) {
        if (section.Length < 12 || !section[..4].SequenceEqual("TAGX"u8))
            throw new MobiFormatException("The index has no TAGX section.");

        var firstEntry = Int32(section, 4);
        var tags = new List<TagSpec>();
        for (var i = 12; i + 4 <= firstEntry && i + 4 <= section.Length; i += 4)
            tags.Add(new TagSpec(section[i], section[i + 1], section[i + 2], section[i + 3] == 1));

        return (Int32(section, 8), tags);
    }

    private static void ReadEntries(
        ReadOnlySpan<byte> record, int controlBytes, List<TagSpec> tags, int codepage, List<IndexEntry> sink) {
        var idxt = Int32(record, EntriesStartOffset);
        var count = Int32(record, RecordCountOffset);
        if (idxt + 4L + count * 2L > record.Length || !record.Slice(idxt, 4).SequenceEqual("IDXT"u8))
            throw new MobiFormatException("An index record has a damaged entry table.");

        for (var i = 0; i < count; i++) {
            // An entry runs up to the next one; the last one ends where the entry table begins.
            var start = U16(record, idxt + 4 + i * 2);
            var end = i + 1 < count ? U16(record, idxt + 4 + (i + 1) * 2) : idxt;
            if (start >= end || end > record.Length)
                throw new MobiFormatException("An index entry has an invalid extent.");

            var entry = record[start..end];
            var nameLength = Math.Min(entry[0], entry.Length - 1);
            var name = MobiText.Decode(entry.Slice(1, nameLength), codepage);

            sink.Add(new IndexEntry(name, ReadTags(controlBytes, tags, entry[(1 + nameLength)..])));
        }
    }

    /// <summary>
    /// Decodes the tag values of one entry: control bytes first, then the variable-width values of every announced tag.
    /// </summary>
    private static Dictionary<int, IReadOnlyList<int>> ReadTags(int controlBytes, List<TagSpec> tags, ReadOnlySpan<byte> data) {
        var announced = new List<(int Tag, int? Count, int ByteLength, int PerEntry)>();
        var controlIndex = 0;
        var position = controlBytes;

        foreach (var spec in tags) {
            if (spec.EndsControlByte) {
                controlIndex++;
                continue;
            }

            if (controlIndex >= controlBytes || controlIndex >= data.Length) break;

            var value = data[controlIndex] & spec.Mask;
            if (value == 0) continue;

            if (value == spec.Mask) {
                if (BitOperations.PopCount((uint)spec.Mask) > 1) {
                    // Every bit set in a multi-bit mask: the length in bytes of the values follows the control bytes.
                    var (byteLength, used) = VariableWidthInt.Read(data, position);
                    position += used;
                    announced.Add((spec.Tag, null, byteLength, spec.ValuesPerEntry));
                } else {
                    announced.Add((spec.Tag, 1, 0, spec.ValuesPerEntry));
                }
            } else {
                var mask = spec.Mask;
                while ((mask & 1) == 0) {
                    mask >>= 1;
                    value >>= 1;
                }

                announced.Add((spec.Tag, value, 0, spec.ValuesPerEntry));
            }
        }

        var result = new Dictionary<int, IReadOnlyList<int>>();
        foreach (var (tag, count, byteLength, perEntry) in announced) {
            var values = new List<int>();

            if (count is { } valueCount) {
                for (var i = 0; i < valueCount * perEntry; i++)
                    values.Add(ReadValue(data, ref position, out _));
            } else {
                for (var consumed = 0; consumed < byteLength;) {
                    values.Add(ReadValue(data, ref position, out var used));
                    consumed += used;
                }
            }

            result[tag] = values;
        }

        return result;
    }

    private static int ReadValue(ReadOnlySpan<byte> data, ref int position, out int used) {
        var (value, length) = VariableWidthInt.Read(data, position);
        if (length == 0) throw new MobiFormatException("An index entry is truncated.");

        position += length;
        used = length;
        return value;
    }

    /// <summary>Reads the string records: items are length-prefixed, and an item's key is record * 0x10000 + its offset.</summary>
    private static Dictionary<int, string> ReadStrings(PalmDatabase database, int firstRecord, int count, int codepage) {
        var strings = new Dictionary<int, string>();

        for (var r = 0; r < count; r++) {
            var record = database.Record(firstRecord + r).Span;
            var position = 0;

            while (position < record.Length) {
                var (length, used) = VariableWidthInt.Read(record, position);
                if (length > 0 && (long)position + used + length <= record.Length)
                    strings[r * 0x10000 + position] = MobiText.Decode(record.Slice(position + used, length), codepage);

                position += used + length;
            }
        }

        return strings;
    }
}
