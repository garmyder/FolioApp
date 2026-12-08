// Folio.Formats.Fb2/Fb2File.cs

using System.Text;
using System.Text.RegularExpressions;
using Folio.Formats.Shared;

namespace Folio.Formats.Fb2;

/// <summary>A decoded &lt;binary&gt; payload together with its declared content type.</summary>
internal readonly record struct Fb2Binary(byte[] Data, string? ContentType);

/// <summary>
/// Read-only view over the raw bytes of an FB2 file. The &lt;description&gt; block and &lt;binary&gt; payloads
/// are located by ASCII tag search — no XML parsing and no whole-file decoding — because the &lt;body&gt;
/// of real-world files is frequently malformed and can be tens of megabytes.
/// </summary>
internal sealed partial class Fb2File {
    private const int MaxBinaryBytes = 32 * 1024 * 1024;

    private readonly ReadOnlyMemory<byte> _bytes;
    private readonly Encoding _encoding;

    private Fb2File(ReadOnlyMemory<byte> bytes, Encoding encoding) {
        _bytes = bytes;
        _encoding = encoding;
    }

    /// <summary>
    /// Wraps an already loaded stream. UTF-16 text is transcoded to UTF-8 once, so that tags
    /// stay ASCII-searchable; every ASCII-compatible encoding (UTF-8, windows-1251) is used as is.
    /// </summary>
    public static Fb2File Open(Stream content) {
        var bytes = ReadBytes(content);
        var encoding = Fb2EncodingDetector.Detect(bytes.Span);

        if (encoding.CodePage is 1200 or 1201) {
            bytes = Encoding.UTF8.GetBytes(encoding.GetString(bytes.Span));
            encoding = Encoding.UTF8;
        }

        return new Fb2File(bytes, encoding);
    }

    /// <summary>
    /// Returns "&lt;FictionBook ...&gt;&lt;description&gt;...&lt;/description&gt;&lt;/FictionBook&gt;" as sanitized text,
    /// or null when the file has no description. The original root tag is kept for its xmlns declarations.
    /// </summary>
    public string? ReadDescriptionFragment() {
        var bytes = _bytes.Span;

        var rootStart = bytes.IndexOf("<FictionBook"u8);
        if (rootStart < 0) return null;

        var rootEnd = IndexOf(bytes, ">"u8, rootStart);
        if (rootEnd < 0) return null;

        var descriptionStart = IndexOf(bytes, "<description"u8, rootEnd);
        if (descriptionStart < 0) return null;

        var descriptionEnd = IndexOf(bytes, "</description>"u8, descriptionStart);
        if (descriptionEnd < 0) return null;
        descriptionEnd += "</description>"u8.Length;

        var rootTag = _encoding.GetString(bytes[rootStart..(rootEnd + 1)]);
        var description = _encoding.GetString(bytes[descriptionStart..descriptionEnd]);

        // Only this small slice is sanitized and parsed — the body is never decoded.
        return XmlSanitizer.Sanitize($"{rootTag}{description}</FictionBook>");
    }

    /// <summary>Finds and decodes the &lt;binary id="..."&gt; payload, or returns null when it is absent or corrupt.</summary>
    public Fb2Binary? FindBinary(string id) {
        var bytes = _bytes.Span;

        for (var tagStart = IndexOf(bytes, "<binary"u8, 0);
             tagStart >= 0;
             tagStart = IndexOf(bytes, "<binary"u8, tagStart + 1)) {
            var tagEnd = IndexOf(bytes, ">"u8, tagStart);
            if (tagEnd < 0) return null;
            if (bytes[tagEnd - 1] == (byte)'/') continue; // self-closing: no payload

            var tag = _encoding.GetString(bytes[tagStart..tagEnd]);
            if (AttributeValue(tag, "id") != id) continue;

            var payloadStart = tagEnd + 1;
            var payloadEnd = IndexOf(bytes, "</binary>"u8, payloadStart);
            if (payloadEnd < 0) return null;

            return DecodePayload(bytes[payloadStart..payloadEnd], AttributeValue(tag, "content-type"));
        }

        return null;
    }

    private static Fb2Binary? DecodePayload(ReadOnlySpan<byte> base64, string? contentType) {
        if (base64.Length / 4 * 3 > MaxBinaryBytes) return null;

        try {
            // Convert skips the line breaks that FB2 writers wrap base64 with.
            return new Fb2Binary(Convert.FromBase64String(Encoding.ASCII.GetString(base64)), contentType);
        } catch (FormatException) {
            return null;
        }
    }

    // Zero-copy when the host hands over a MemoryStream (the normal case); otherwise copies once.
    private static ReadOnlyMemory<byte> ReadBytes(Stream content) {
        if (content is MemoryStream memory && memory.TryGetBuffer(out var segment))
            return segment.AsMemory()[(int)memory.Position..];

        using var copy = new MemoryStream();
        content.CopyTo(copy);
        return copy.ToArray();
    }

    private static int IndexOf(ReadOnlySpan<byte> span, ReadOnlySpan<byte> value, int start) {
        var offset = span[start..].IndexOf(value);
        return offset < 0 ? -1 : start + offset;
    }

    private static string? AttributeValue(string tag, string name) {
        foreach (Match match in TagAttribute().Matches(tag)) {
            if (match.Groups["name"].Value == name) return match.Groups["value"].Value;
        }

        return null;
    }

    [GeneratedRegex("""(?<![\w:.-])(?<name>[\w:.-]+)\s*=\s*(?<q>["'])(?<value>.*?)\k<q>""")]
    private static partial Regex TagAttribute();
}
