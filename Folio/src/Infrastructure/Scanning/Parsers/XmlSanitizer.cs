// src/Infrastructure/Scanning/Parsers/XmlSanitizer.cs

using System.Buffers;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Folio.Infrastructure.Scanning.Parsers;

/// <summary>
/// Repairs the usual defects of real-world book XML before parsing, so that one cosmetic field
/// (a free-form description with a bare "&amp;" or a stray control character) cannot fail the whole document.
/// </summary>
internal static partial class XmlSanitizer {
    private static readonly HashSet<string> XmlEntities = ["amp", "lt", "gt", "quot", "apos"];

    // Anything that may need repair; text without these characters is returned untouched (no allocations).
    private static readonly SearchValues<char> SuspectChars = SearchValues.Create(BuildSuspectChars());

    public static string Sanitize(string xml) {
        if (xml.AsSpan().IndexOfAny(SuspectChars) < 0) return xml;

        var text = InvalidCharacters().Replace(xml, string.Empty);
        return Reference().Replace(text, Repair);
    }

    // A bare "&" becomes "&amp;"; HTML named entities (e.g. &nbsp;) become numeric references;
    // unknown ones are escaped; numeric references to characters illegal in XML are dropped.
    private static string Repair(Match match) {
        var reference = match.Groups[1].Value;
        if (reference.Length == 0) return "&amp;";
        if (reference[0] == '#') return IsValidCharReference(reference) ? match.Value : string.Empty;
        if (XmlEntities.Contains(reference[..^1])) return match.Value;

        var decoded = WebUtility.HtmlDecode(match.Value);
        return decoded == match.Value
            ? "&amp;" + reference
            : string.Concat(decoded.EnumerateRunes().Select(rune => $"&#{rune.Value};"));
    }

    // Reference looks like "#123;" or "#x1F;".
    private static bool IsValidCharReference(string reference) {
        var digits = reference.AsSpan(1, reference.Length - 2);
        var style = NumberStyles.None;
        if (digits[0] is 'x' or 'X') {
            digits = digits[1..];
            style = NumberStyles.AllowHexSpecifier;
        }

        return int.TryParse(digits, style, CultureInfo.InvariantCulture, out var codePoint) && IsXmlChar(codePoint);
    }

    private static bool IsXmlChar(int c) =>
        c is 0x9 or 0xA or 0xD or (>= 0x20 and <= 0xD7FF) or (>= 0xE000 and <= 0xFFFD) or (>= 0x10000 and <= 0x10FFFF);

    private static string BuildSuspectChars() {
        var sb = new StringBuilder("&\uFFFE\uFFFF");
        for (var c = 0; c < 0x20; c++) {
            if (c is not (9 or 10 or 13)) sb.Append((char)c);
        }
        for (var c = 0xD800; c <= 0xDFFF; c++) sb.Append((char)c);
        return sb.ToString();
    }

    // Characters that are not allowed in XML 1.0 at all, including unpaired surrogates.
    [GeneratedRegex(@"[\x00-\x08\x0B\x0C\x0E-\x1F\uFFFE\uFFFF]|[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]")]
    private static partial Regex InvalidCharacters();

    // An ampersand with an optional well-formed reference after it.
    [GeneratedRegex(@"&(#[0-9]+;|#[xX][0-9a-fA-F]+;|[A-Za-z][A-Za-z0-9]*;)?")]
    private static partial Regex Reference();
}
