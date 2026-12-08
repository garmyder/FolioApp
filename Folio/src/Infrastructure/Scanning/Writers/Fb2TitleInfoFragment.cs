// src/Infrastructure/Scanning/Writers/Fb2TitleInfoFragment.cs

using System.IO;
using System.Xml;
using System.Xml.Linq;
using Folio.Infrastructure.Scanning.Parsers;

namespace Folio.Infrastructure.Scanning.Writers;

/// <summary>
/// Isolates and parses the &lt;title-info&gt; fragment of an FB2 document by plain text
/// search (not full-document XML parsing) — shared by every writer that point-edits
/// title-info without touching the rest of the file (title/genres/... and now cover).
/// </summary>
internal static class Fb2TitleInfoFragment {
    public static (int Start, int End)? ExtractSlice(string fullText) {
        var start = fullText.IndexOf("<title-info", StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;

        var end = fullText.IndexOf("</title-info>", start, StringComparison.OrdinalIgnoreCase);
        if (end < 0) return null;

        return (start, end + "</title-info>".Length);
    }

    /// <summary>
    /// Wraps the isolated slice in the file's actual root tag (not a guessed/hardcoded one)
    /// so its real xmlns/xmlns:xlink declarations are available — &lt;coverpage&gt;'s
    /// xlink:href attribute would otherwise fail to resolve in isolation.
    /// </summary>
    public static XElement Parse(string fullText, (int Start, int End) slice) {
        var rootStart = fullText.IndexOf("<FictionBook", StringComparison.OrdinalIgnoreCase);
        var rootTagEnd = rootStart >= 0 ? fullText.IndexOf('>', rootStart) : -1;
        var rootOpenTag = rootTagEnd > 0 ? fullText[rootStart..(rootTagEnd + 1)] : "<FictionBook>";

        var wrapped = XmlSanitizer.Sanitize(
            $"{rootOpenTag}{fullText[slice.Start..slice.End]}</FictionBook>");

        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore };
        using var stringReader = new StringReader(wrapped);
        using var reader = XmlReader.Create(stringReader, settings);

        var wrappedRoot = XElement.Load(reader, LoadOptions.PreserveWhitespace);
        return wrappedRoot.Element(Fb2Elements.TitleInfo)!;
    }

    public static string Serialize(XElement titleInfo) =>
        titleInfo.ToString(SaveOptions.DisableFormatting);
}
