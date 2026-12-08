// Folio.Formats/Shared/XmlDocuments.cs

using System.Xml;
using System.Xml.Linq;

namespace Folio.Formats.Shared;

/// <summary>Parsing of the XML/XHTML documents found inside book files.</summary>
internal static class XmlDocuments {
    // Converters such as kindlegen drop the namespace declarations from the markup but keep the prefixed
    // attributes (epub:type), so the well-known prefixes are declared up front instead of failing on them.
    private static readonly (string Prefix, string Uri)[] KnownPrefixes = [
        ("epub", "http://www.idpf.org/2007/ops"),
        ("xlink", "http://www.w3.org/1999/xlink")
    ];

    /// <summary>
    /// Parses document text from a real-world book: common defects (HTML named entities, bare ampersands,
    /// illegal characters) are repaired first, and whitespace is preserved because it is significant between inline elements.
    /// </summary>
    public static XDocument Parse(string text) {
        var names = new NameTable();
        var namespaces = new XmlNamespaceManager(names);
        foreach (var (prefix, uri) in KnownPrefixes)
            namespaces.AddNamespace(prefix, uri);

        using var reader = XmlReader.Create(
            new StringReader(XmlSanitizer.Sanitize(text)),
            new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                CheckCharacters = false
            },
            new XmlParserContext(names, namespaces, xmlLang: null, XmlSpace.Preserve));

        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }
}
