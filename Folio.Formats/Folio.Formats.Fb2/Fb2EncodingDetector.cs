// Folio.Formats.Fb2/Fb2EncodingDetector.cs

using System.Text;
using System.Text.RegularExpressions;

namespace Folio.Formats.Fb2;

/// <summary>
/// Detects the encoding of an FB2 file: BOM → XML declaration → Cyrillic byte-frequency heuristic → UTF-8.
/// Handles UTF-8, UTF-16 LE/BE and code-page encodings such as windows-1251
/// (the code-page provider is registered by <see cref="Fb2FormatModule"/>).
/// </summary>
internal static partial class Fb2EncodingDetector {
    private const int HeaderLength = 256;

    public static Encoding Detect(ReadOnlySpan<byte> bytes) {
        var header = bytes[..Math.Min(bytes.Length, HeaderLength)];

        return FromBom(header)
               ?? FromXmlDeclaration(header)
               ?? FromHeuristic(header)
               ?? Encoding.UTF8;
    }

    private static Encoding? FromBom(ReadOnlySpan<byte> header) => header switch {
        [0xEF, 0xBB, 0xBF, ..] => Encoding.UTF8,
        [0xFF, 0xFE, ..] => Encoding.Unicode,
        [0xFE, 0xFF, ..] => Encoding.BigEndianUnicode,
        _ => null
    };

    private static Encoding? FromXmlDeclaration(ReadOnlySpan<byte> header) {
        // Latin-1 maps every byte to a char, so any single-byte encoding is safe to scan.
        var match = XmlDeclarationEncoding().Match(Encoding.Latin1.GetString(header));
        if (!match.Success) return null;

        try {
            return Encoding.GetEncoding(match.Groups["name"].Value);
        } catch (ArgumentException) {
            return null; // unknown encoding name — fall through to the heuristic
        }
    }

    // windows-1251 Cyrillic bytes (0xC0-0xFF) are far more frequent than valid UTF-8 two-byte sequences in such text.
    private static Encoding? FromHeuristic(ReadOnlySpan<byte> header) {
        int win1251 = 0, utf8Sequences = 0;

        for (var i = 0; i < header.Length - 1; i++) {
            if (header[i] >= 0xC0) win1251++;
            if ((header[i] & 0xE0) == 0xC0 && (header[i + 1] & 0xC0) == 0x80) utf8Sequences++;
        }

        return win1251 > utf8Sequences * 2 && win1251 > 5 ? Encoding.GetEncoding(1251) : null;
    }

    // <?xml version="1.0" encoding="windows-1251"?>
    [GeneratedRegex("""<\?xml[^>]*?encoding\s*=\s*(?<q>["'])(?<name>[^"']+)\k<q>""", RegexOptions.IgnoreCase)]
    private static partial Regex XmlDeclarationEncoding();
}
