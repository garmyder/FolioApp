// Folio.Formats.Mobi/Container/MobiHeader.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

using System;
using Folio.Formats.Mobi.Text;
using static Folio.Formats.Mobi.Container.BigEndian;

namespace Folio.Formats.Mobi.Container;

/// <summary>
/// The fields of record 0 that matter for extraction. All offsets are relative to the start of record 0,
/// where the 16-byte PalmDOC header and the MOBI header that follows it share one address space.
/// </summary>
internal sealed class MobiHeader {
    public const int CompressionNone = 1;
    public const int CompressionPalmDoc = 2;
    public const int CompressionHuffCdic = 17480;

    /// <summary>Record 0 holds the headers, so the text always starts at record 1.</summary>
    public const int FirstTextRecord = 1;

    public int Compression { get; private init; }
    public int TextLength { get; private init; }
    public int TextRecordCount { get; private init; }
    public int Encryption { get; private init; }
    public int Codepage { get; private init; }
    public int Version { get; private init; }
    public int FirstNonText { get; private init; }
    public int Locale { get; private init; }
    public int FirstResource { get; private init; }
    public int HuffOffset { get; private init; }
    public int HuffCount { get; private init; }
    public int ExtraDataFlags { get; private init; }

    // KF8-only section pointers.
    public int FdstRecord { get; private init; }
    public int NcxIndex { get; private init; }
    public int FragmentIndex { get; private init; }
    public int SkeletonIndex { get; private init; }
    public int GuideIndex { get; private init; }

    /// <summary>The "full name" of the book from the MOBI header, or null when absent.</summary>
    public string? Title { get; private init; }

    public ExthRecords Exth { get; private init; } = ExthRecords.Empty;

    public bool IsKf8 => Version >= 8;

    /// <summary>The index just past the final text record.</summary>
    public int LastTextRecord => FirstTextRecord + TextRecordCount;

    public static MobiHeader Parse(ReadOnlySpan<byte> record0) {
        if (record0.Length < 20)
            throw new MobiFormatException($"Record 0 is too small ({record0.Length} bytes).");
        if (!record0.Slice(16, 4).SequenceEqual("MOBI"u8))
            throw new MobiFormatException("Record 0 is not a MOBI header.");

        var codepage = Int32(record0, 0x1c);
        var headerLength = Int32(record0, 0x14);
        var version = Int32(record0, 0x24);
        var isKf8 = version >= 8;

        var titleOffset = Int32(record0, 0x54);
        var titleLength = Int32(record0, 0x58);
        var title = titleOffset > 0 && titleLength > 0 && (long)titleOffset + titleLength <= record0.Length
            ? MobiText.Decode(record0.Slice(titleOffset, titleLength), codepage).Trim()
            : null;

        var exthFlags = U32(record0, 0x80);

        return new MobiHeader {
            Compression = U16(record0, 0x00),
            TextLength = Int32(record0, 0x04),
            TextRecordCount = U16(record0, 0x08),
            Encryption = U16(record0, 0x0c),
            Codepage = codepage,
            Version = version,
            FirstNonText = Int32(record0, 0x50),
            Locale = Int32(record0, 0x5c),
            FirstResource = Int32(record0, 0x6c),
            HuffOffset = Int32(record0, 0x70),
            HuffCount = Int32(record0, 0x74),

            // The trailing-entry flags only exist in headers long enough to hold them.
            ExtraDataFlags = headerLength >= 0xe4 ? U16(record0, 0xf2) : 0,

            // KF8 reuses the record-number slots that MOBI 6 spends on the first/last content record pair.
            FdstRecord = isKf8 ? Int32(record0, 0xc0) : 0,
            NcxIndex = Int32(record0, 0xf4),
            FragmentIndex = isKf8 ? Int32(record0, 0xf8) : 0,
            SkeletonIndex = isKf8 ? Int32(record0, 0xfc) : 0,
            GuideIndex = isKf8 ? Int32(record0, 0x104) : 0,

            Title = string.IsNullOrEmpty(title) ? null : title,
            Exth = (exthFlags & 0x40) != 0 ? ExthRecords.Parse(record0, 16 + headerLength, codepage) : ExthRecords.Empty
        };
    }
}
