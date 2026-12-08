// Folio.Formats.Mobi/Resources/ResourceLoader.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using System.Collections.Generic;
using Folio.Formats.Mobi.Container;

namespace Folio.Formats.Mobi.Resources;

/// <summary>Indexes the image records that follow the text.</summary>
internal static class ResourceLoader {
    /// <summary>
    /// Non-image records (FDST, FLIS, SRCS and friends) keep their slot, so the 1-based indices
    /// that the markup uses (kindle:embed:0007) stay aligned.
    /// </summary>
    public static Dictionary<int, MobiResource> Load(PalmDatabase database, MobiHeader header) {
        var resources = new Dictionary<int, MobiResource>();
        var start = StartIndex(database, header);
        if (start == 0) return resources;

        for (var i = start; i < database.Count; i++) {
            var record = database.Record(i);
            if (Detect(record.Span) is not { } kind) continue;

            var index = i - start + 1;
            resources[index] = new MobiResource(index, kind, record);
        }

        return resources;
    }

    /// <summary>Finds the cover through its EXTH offset (falling back to the thumbnail) without indexing every image.</summary>
    public static MobiResource? FindCover(PalmDatabase database, MobiHeader header) {
        var start = StartIndex(database, header);
        if (start == 0) return null;

        foreach (var tag in new[] { ExthTag.CoverOffset, ExthTag.ThumbOffset }) {
            if (header.Exth.Number(tag) is not { } offset) continue;

            var recordIndex = start + (long)offset;
            if (recordIndex >= database.Count) continue;

            var record = database.Record((int)recordIndex);
            if (Detect(record.Span) is { } kind)
                return new MobiResource((int)(recordIndex - start + 1), kind, record);
        }

        return null;
    }

    // Returns the first record of the image section, or 0 when the book declares none.
    private static int StartIndex(PalmDatabase database, MobiHeader header) {
        var start = header.FirstResource;
        if (start <= 0 || start >= database.Count)
            start = header.FirstNonText;

        return start <= 0 || start >= database.Count ? 0 : start;
    }

    private static ImageKind? Detect(ReadOnlySpan<byte> record) {
        if (record.Length < 8) return null;

        if (record[0] == 0xFF && record[1] == 0xD8 && record[2] == 0xFF) return ImageKind.Jpeg;
        if (record.Slice(1, 3).SequenceEqual("PNG"u8)) return ImageKind.Png;
        if (record[..3].SequenceEqual("GIF"u8)) return ImageKind.Gif;
        if (record[0] == (byte)'B' && record[1] == (byte)'M') return ImageKind.Bmp;

        return null;
    }
}
