// Folio.Formats.Mobi/Kf8/Writing/PalmDbWriter.cs

using System.Text;
using System.Text.RegularExpressions;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Writes the PalmDB container: the header, the record table and the records.</summary>
internal static partial class PalmDbWriter {
    private const int NameSize = 32;
    private const int HeaderSize = 78;

    public static byte[] Write(string title, IReadOnlyList<byte[]> records, uint timestamp) {
        var writer = new BigEndianWriter();
        writer.Bytes(BuildName(title))
            .U16(0).U16(0)                                      // attributes, version
            .U32(timestamp).U32(timestamp).U32(0)               // created, modified, backed up
            .U32(0).U32(0).U32(0)                               // modification number, app info, sort info
            .Ascii("BOOKMOBI")
            .U32(2 * records.Count - 1).U32(0)                  // unique id seed, next record list
            .U16(records.Count);

        var offset = HeaderSize + 8 * records.Count + 2;        // two zero bytes follow the record table
        for (var i = 0; i < records.Count; i++) {
            writer.U32(offset).U8(0).U8(0).U16(2 * i);          // offset, attributes, 3-byte unique id
            offset += records[i].Length;
        }

        writer.Zeros(2);
        foreach (var record in records) writer.Bytes(record);

        return writer.ToArray();
    }

    /// <summary>
    /// The database name: characters that file systems dislike are dropped, runs of whitespace become '_', and a name over
    /// 31 bytes is cut to 28 bytes (not inside a UTF-8 character) plus "...".
    /// </summary>
    public static byte[] BuildName(string title) {
        var clean = Whitespace().Replace(InvalidCharacters().Replace(title, "").Trim(), "_");
        var bytes = Encoding.UTF8.GetBytes(clean);

        if (bytes.Length > NameSize - 1) {
            var cut = 28;
            while (cut > 0 && (bytes[cut] & 0xC0) == 0x80) cut--;
            bytes = [.. bytes[..cut], .. "..."u8];
        }

        var name = new byte[NameSize];
        bytes.CopyTo(name, 0);
        return name;
    }

    [GeneratedRegex("""["()*/:<>?\[\\\]|]""")]
    private static partial Regex InvalidCharacters();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
