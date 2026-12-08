// Folio.Formats.Mobi/Kf8/Writing/IndexBuilder.cs

using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Builds an INDX index: one header record (TAGX, last entry name and count of every data record, IDXT) followed by data records.
/// A data record is cut when 196 + the bytes of its entries + 2 per entry would exceed <see cref="MaxDataRecordSize"/>.
/// </summary>
internal static class IndexBuilder {
    private const int RecordHeaderSize = 192;
    private const int Utf8CodePage = 65001;
    private const int MaxDataRecordSize = 64504;

    /// <param name="cncxRecordCount">How many CNCX records follow the index; the header announces them.</param>
    /// <returns>The header record followed by the data records.</returns>
    public static IReadOnlyList<byte[]> Build(IReadOnlyList<IndexRow> entries, IndexSchema schema, int cncxRecordCount) {
        if (entries.Count == 0) throw new ArgumentException("An index needs at least one entry.", nameof(entries));

        var encoded = entries.Select(entry => EncodeEntry(entry, schema)).ToList();
        var groups = Split(encoded);

        var records = new List<byte[]> { BuildHeader(entries, groups, schema, cncxRecordCount) };
        records.AddRange(groups.Select(group => BuildDataRecord(encoded, group)));
        return records;
    }

    private static List<(int First, int Count)> Split(List<byte[]> encoded) {
        var groups = new List<(int First, int Count)>();
        int first = 0, bytes = 0;

        for (var i = 0; i < encoded.Count; i++) {
            if (i > first && 196 + bytes + encoded[i].Length + 2 * (i - first + 1) > MaxDataRecordSize) {
                groups.Add((first, i - first));
                first = i;
                bytes = 0;
            }

            bytes += encoded[i].Length;
        }

        groups.Add((first, encoded.Count - first));
        return groups;
    }

    private static byte[] EncodeEntry(IndexRow entry, IndexSchema schema) {
        var name = Encoding.UTF8.GetBytes(entry.Name);
        if (name.Length > byte.MaxValue) throw new InvalidOperationException($"The index entry name '{entry.Name}' is too long.");

        var control = 0;
        var values = new ArrayBufferWriter<byte>(16);

        foreach (var tag in schema.Tags) {
            if (!entry.Values.TryGetValue(tag.Tag, out var tagValues)) continue;

            if (tagValues.Length % tag.ValuesPerGroup != 0)
                throw new InvalidOperationException($"Tag {tag.Tag} of '{entry.Name}' has {tagValues.Length} values, not a multiple of {tag.ValuesPerGroup}.");

            control |= tagValues.Length / tag.ValuesPerGroup << tag.Shift;
            foreach (var value in tagValues) Vwi.Write(values, value);
        }

        return new BigEndianWriter().U8((byte)name.Length).Bytes(name).U8((byte)control).Bytes(values.WrittenSpan).ToArray();
    }

    private static byte[] BuildDataRecord(List<byte[]> encoded, (int First, int Count) group) {
        var offsets = new List<int>(group.Count);
        var body = new BigEndianWriter();

        for (var i = group.First; i < group.First + group.Count; i++) {
            offsets.Add(RecordHeaderSize + body.Length);
            body.Bytes(encoded[i]);
        }

        body.PadTo(4);                                  // the entries are padded to 4 bytes before IDXT

        var writer = new BigEndianWriter();
        writer.Ascii("INDX").U32(RecordHeaderSize).U32(0).U32(1).U32(0)
            .U32(RecordHeaderSize + body.Length)        // offset of IDXT
            .U32(group.Count)
            .U32(0xFFFFFFFF).U32(0xFFFFFFFF)
            .PadToLength(RecordHeaderSize);

        return writer.Bytes(body.ToArray()).Bytes(BuildIdxt(offsets)).ToArray();
    }

    private static byte[] BuildHeader(IReadOnlyList<IndexRow> entries, List<(int First, int Count)> groups, IndexSchema schema, int cncxRecordCount) {
        var tagx = schema.BuildTagx();

        // Per data record: the name of its last entry and its entry count.
        var tail = new BigEndianWriter();
        var tupleOffsets = new List<int>();
        foreach (var (first, count) in groups) {
            tupleOffsets.Add(RecordHeaderSize + tagx.Length + tail.Length);
            var last = Encoding.UTF8.GetBytes(entries[first + count - 1].Name);
            tail.U8((byte)last.Length).Bytes(last).U16(count);
        }

        tail.Zeros((4 - (RecordHeaderSize + tagx.Length + tail.Length) % 4) % 4);       // IDXT starts on a 4-byte boundary

        var header = new byte[RecordHeaderSize];
        "INDX"u8.CopyTo(header);
        void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(offset), value);
        Put(0x04, RecordHeaderSize);
        Put(0x10, 2);
        Put(0x14, (uint)(RecordHeaderSize + tagx.Length + tail.Length));    // offset of IDXT
        Put(0x18, (uint)groups.Count);
        Put(0x1c, Utf8CodePage);
        Put(0x20, 0xFFFFFFFF);
        Put(0x24, (uint)entries.Count);
        Put(0x34, (uint)cncxRecordCount);
        Put(0xb4, RecordHeaderSize);                                         // offset of TAGX

        return new BigEndianWriter().Bytes(header).Bytes(tagx).Bytes(tail.ToArray()).Bytes(BuildIdxt(tupleOffsets)).ToArray();
    }

    /// <summary>IDXT: the signature and a 16-bit offset per item, padded to 4 bytes.</summary>
    private static byte[] BuildIdxt(IReadOnlyList<int> offsets) {
        var writer = new BigEndianWriter().Ascii("IDXT");
        foreach (var offset in offsets) writer.U16(offset);

        return writer.PadTo(4).ToArray();
    }
}
