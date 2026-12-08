// Folio.Formats.Mobi/Kf8/Writing/Record0Builder.cs

using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Where the other records of the file are, as record numbers (record 0 is the one being built).</summary>
internal sealed record RecordLayout(
    int TextRecordCount,
    int? FirstImage,
    int Fdst,
    int Fcis,
    int Flis,
    int Datp,
    int Ncx,
    int Fragment,
    int Skeleton);

/// <summary>Builds record 0: the PalmDOC header, the 264-byte MOBI header, the EXTH block and the title.</summary>
internal static class Record0Builder {
    /// <summary>Record 0 is padded with zeros to this size and only grows when the title and the EXTH block do not fit.</summary>
    private const int MinimumSize = 8892;
    private const int MobiHeaderSize = 264;
    private const int PalmDocHeaderSize = 16;
    private const uint None = 0xFFFFFFFF;

    public static byte[] Build(Kf8Metadata metadata, RecordLayout layout, uint uid, int textLength, int flowCount,
        int imageCount, int? coverIndex, bool hasThumbnail) {
        var exth = ExthBuilder.Build(metadata, uid, imageCount, coverIndex, hasThumbnail);
        var title = Encoding.UTF8.GetBytes(metadata.Title);

        var header = new byte[MobiHeaderSize];
        void Put(int offset, uint value) => System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(offset), value);

        // Offsets below are relative to the start of the MOBI header (record offset 16).
        "MOBI"u8.CopyTo(header);
        Put(0x04, MobiHeaderSize);
        Put(0x08, 2);                                       // book
        Put(0x0C, 65001);                                   // UTF-8
        Put(0x10, uid);
        Put(0x14, 8);                                       // KF8
        Put(0x18, (uint)layout.Fragment);                   // the first index record follows the images
        for (var offset = 0x1C; offset < 0x40; offset += 4) Put(offset, None);
        Put(0x40, (uint)layout.TextRecordCount + 2);        // first record that is not text
        Put(0x44, (uint)(PalmDocHeaderSize + MobiHeaderSize + exth.Length));
        Put(0x48, (uint)title.Length);
        Put(0x4C, (uint)MobiLocale.Of(metadata.Language));
        Put(0x58, 8);                                       // minimum version
        Put(0x5C, layout.FirstImage is { } first ? (uint)first : None);
        Put(0x70, 0x50);                                    // EXTH flags
        Put(0x94, None);
        Put(0x98, None);
        Put(0xB0, (uint)layout.Fdst);
        Put(0xB4, (uint)flowCount);
        Put(0xB8, (uint)layout.Fcis);
        Put(0xBC, 1);
        Put(0xC0, (uint)layout.Flis);
        Put(0xC4, 1);
        Put(0xD0, (uint)layout.Datp);
        Put(0xD4, 1);
        Put(0xD8, None);
        Put(0xDC, None);
        Put(0xE0, TextRecords.ExtraDataFlags);
        Put(0xE4, (uint)layout.Ncx);
        Put(0xE8, (uint)layout.Fragment);
        Put(0xEC, (uint)layout.Skeleton);
        foreach (var offset in new[] { 0xF0, 0xF4, 0xF8, 0x100 }) Put(offset, None);

        var writer = new BigEndianWriter();
        writer.U16(2).U16(0)                                // PalmDOC compression, unused
            .U32(textLength)
            .U16(layout.TextRecordCount).U16(FlatTbs.TextRecordSize)
            .U16(0).U16(0)                                  // no encryption
            .Bytes(header).Bytes(exth).Bytes(title);

        return writer.PadToLength(Math.Max(MinimumSize, writer.Length + (4 - writer.Length % 4) % 4)).ToArray();
    }
}
