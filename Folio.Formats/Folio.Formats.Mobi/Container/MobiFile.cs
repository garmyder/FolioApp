// Folio.Formats.Mobi/Container/MobiFile.cs
// Ported from azw3-to-pdf (MIT License): https://github.com/jparkerweb/azw3-to-pdf

namespace Folio.Formats.Mobi.Container;

/// <summary>An opened MOBI-family file: the container plus the header of the half that is read (KF8 when available).</summary>
internal sealed record MobiFile(PalmDatabase Database, MobiHeader Header) {
    public static MobiFile Open(ReadOnlyMemory<byte> data) {
        var database = PalmDatabase.Parse(data);
        var header = MobiHeader.Parse(database.Record(0).Span);

        // A dual-format .azw3 stores the MOBI 6 half first and the KF8 half after a BOUNDARY record; KF8 is preferred.
        if (!header.IsKf8 && FindKf8Boundary(database) is { } start) {
            var kf8 = database.Slice(start);
            if (TryParseHeader(kf8) is { IsKf8: true } kf8Header)
                return new MobiFile(kf8, kf8Header);
        }

        return new MobiFile(database, header);
    }

    private static int? FindKf8Boundary(PalmDatabase database) {
        for (var i = 0; i + 1 < database.Count; i++) {
            if (database.Record(i).Span.SequenceEqual("BOUNDARY"u8))
                return i + 1;
        }

        return null;
    }

    private static MobiHeader? TryParseHeader(PalmDatabase database) {
        try {
            return MobiHeader.Parse(database.Record(0).Span);
        } catch (MobiFormatException) {
            return null;
        }
    }
}
