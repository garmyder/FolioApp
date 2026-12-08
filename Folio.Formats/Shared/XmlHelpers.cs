// Folio.Formats/Shared/XmlHelpers.cs

using System.Xml.Linq;

namespace Folio.Formats.Shared;

/// <summary>Namespace-agnostic XML navigation: book files use varying namespace declarations in the wild.</summary>
internal static class XmlHelpers {
    public static string Local(XElement element) => element.Name.LocalName;

    public static XElement? Child(XElement? parent, string name) =>
        parent?.Elements().FirstOrDefault(e => Local(e) == name);

    public static IEnumerable<XElement> Children(XElement? parent, string name) =>
        parent?.Elements().Where(e => Local(e) == name) ?? [];

    /// <summary>Reads an attribute by local name, ignoring its namespace (e.g. opf:scheme and scheme).</summary>
    public static string? AttributeValue(XElement element, string localName) =>
        element.Attributes().FirstOrDefault(a => a.Name.LocalName == localName)?.Value;
}
