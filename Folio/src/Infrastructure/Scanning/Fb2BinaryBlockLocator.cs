// src/Infrastructure/Scanning/Fb2BinaryBlockLocator.cs

namespace Folio.Infrastructure.Scanning;

/// <summary>
/// Locates a root-level &lt;binary id="..."&gt;...&lt;/binary&gt; block by plain text search
/// (not XML parsing) — binary blocks routinely sit after a malformed &lt;body&gt; that would
/// otherwise fail a full-document XML parse.
/// </summary>
internal static class Fb2BinaryBlockLocator {
    public readonly record struct BinaryBlockSpan(int TagStart, int ContentStart, int ContentEnd, int BlockEnd);

    public static BinaryBlockSpan? Find(string fullText, string id) {
        var searchFrom = 0;
        while (true) {
            var tagStart = fullText.IndexOf("<binary", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (tagStart < 0) return null;

            var tagEnd = fullText.IndexOf('>', tagStart);
            if (tagEnd < 0) return null;

            if (HasId(fullText[tagStart..(tagEnd + 1)], id)) {
                var contentEnd = fullText.IndexOf("</binary>", tagEnd + 1, StringComparison.OrdinalIgnoreCase);
                if (contentEnd < 0) return null;

                return new BinaryBlockSpan(tagStart, tagEnd + 1, contentEnd, contentEnd + "</binary>".Length);
            }

            searchFrom = tagEnd + 1;
        }
    }

    private static bool HasId(string openTag, string id) {
        var idIndex = openTag.IndexOf("id=", StringComparison.OrdinalIgnoreCase);
        if (idIndex < 0) return false;

        var valueStart = idIndex + 3;
        if (valueStart >= openTag.Length) return false;

        var quoteChar = openTag[valueStart];
        if (quoteChar is not ('"' or '\'')) return false;

        valueStart++;
        var valueEnd = openTag.IndexOf(quoteChar, valueStart);
        return valueEnd > 0 && openTag[valueStart..valueEnd] == id;
    }

    public static string StripWhitespace(string raw) {
        var buffer = new char[raw.Length];
        var j = 0;
        foreach (var c in raw)
            if (!char.IsWhiteSpace(c)) buffer[j++] = c;
        return new string(buffer, 0, j);
    }
}
