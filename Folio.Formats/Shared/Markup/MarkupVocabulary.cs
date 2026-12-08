// Folio.Formats/Shared/Markup/MarkupVocabulary.cs

using System.Xml.Linq;

namespace Folio.Formats.Shared.Markup;

/// <summary>XHTML vocabulary shared by the document converter and the note extraction.</summary>
internal static class MarkupVocabulary {
    public static readonly IReadOnlySet<string> InlineTags = new HashSet<string> {
        "a", "abbr", "b", "bdi", "bdo", "big", "br", "cite", "code", "data", "del", "dfn", "em", "font", "i",
        "img", "ins", "kbd", "label", "mark", "q", "s", "samp", "small", "span", "strike", "strong", "sub",
        "sup", "time", "tt", "u", "var"
    };

    /// <summary>
    /// True when an element holds block-level content (anything that is not an inline tag, at any depth). Converters
    /// that wrap whole sections in inline elements (kindlegen puts them in spans) are walked like containers,
    /// instead of being flattened into a single paragraph.
    /// </summary>
    public static bool WrapsBlocks(XElement element) =>
        element.Elements().Any(child => !InlineTags.Contains(child.Name.LocalName) || WrapsBlocks(child));

    /// <summary>The CSS classes of an element (case-insensitive).</summary>
    public static HashSet<string> Classes(XElement element) =>
        new(element.Attribute("class")?.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) ?? [],
            StringComparer.OrdinalIgnoreCase);
}
