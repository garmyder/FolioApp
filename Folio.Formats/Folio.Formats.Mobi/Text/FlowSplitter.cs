// Folio.Formats.Mobi/Text/FlowSplitter.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using Folio.Formats.Mobi.Container;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Text;

/// <summary>Carves the decompressed text into KF8 flows using the FDST record; MOBI 6 files have a single flow.</summary>
internal static class FlowSplitter {
    public static IReadOnlyList<ReadOnlyMemory<byte>> Split(PalmDatabase database, MobiHeader header, byte[] raw) {
        // Without a flow table the declared text length is authoritative: text records are padded, so the tail is noise.
        IReadOnlyList<ReadOnlyMemory<byte>> Whole() =>
            [header.TextLength > 0 && raw.Length > header.TextLength ? raw.AsMemory(0, header.TextLength) : raw.AsMemory()];

        if (!header.IsKf8 || header.FdstRecord <= 0) return Whole();

        var fdst = database.Record(header.FdstRecord).Span;
        if (fdst.Length < 12 || !fdst[..4].SequenceEqual("FDST"u8)) return Whole();

        var count = Int32(fdst, 8);
        if (count <= 0 || 12L + count * 8L > fdst.Length) return Whole();

        var flows = new List<ReadOnlyMemory<byte>>();
        for (var i = 0; i < count; i++) {
            var start = Int32(fdst, 12 + i * 8);
            var end = Int32(fdst, 12 + i * 8 + 4);
            if (start > end || end > raw.Length) continue;

            flows.Add(raw.AsMemory(start, end - start));
        }

        return flows.Count > 0 ? flows : Whole();
    }
}
