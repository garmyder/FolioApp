// Folio.Formats.Pdf/XmpMetadata.cs

using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;

namespace Folio.Formats.Pdf;

/// <summary>
/// Read-only access to the XMP packet of a PDF. An absent or unreadable packet behaves like an empty one,
/// so a damaged fallback source can never fail the import.
/// </summary>
internal sealed class XmpMetadata {
    public static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    public static readonly XNamespace Basic = "http://ns.adobe.com/xap/1.0/";

    private static readonly XNamespace Rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
    private static readonly XmpMetadata Empty = new(null);

    private readonly XDocument? _document;

    private XmpMetadata(XDocument? document) => _document = document;

    public static XmpMetadata From(PdfDocument pdf) {
        if (!pdf.TryGetXmpMetadata(out var packet)) return Empty;

        try {
            return new XmpMetadata(packet.GetXDocument());
        } catch (XmlException) {
            return Empty;
        }
    }

    /// <summary>
    /// Reads all values of a property, unwrapping the standard RDF containers
    /// (rdf:Alt / rdf:Seq / rdf:Bag with rdf:li children) as well as a bare inline value.
    /// </summary>
    public IReadOnlyList<string> Values(XName property) {
        var element = _document?.Descendants(property).FirstOrDefault();
        if (element is null) return [];

        var items = element.Descendants(Rdf + "li")
            .Select(li => li.Value.Trim())
            .Where(value => value.Length > 0)
            .ToList();
        if (items.Count > 0) return items;

        var direct = element.Value.Trim();
        if (direct.Length == 0) return [];
        return [direct];
    }

    public string? First(XName property) => Values(property).FirstOrDefault();
}
