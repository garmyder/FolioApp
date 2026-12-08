// Folio.Formats.Fb2/Writing/Fb2Xml.cs

using System.Xml.Linq;

namespace Folio.Formats.Fb2.Writing;

/// <summary>FictionBook 2 XML vocabulary shared by the classes that write FB2.</summary>
internal static class Fb2Xml {
    public static readonly XNamespace Fb2 = "http://www.gribuser.ru/xml/fictionbook/2.0";
    public static readonly XNamespace XLink = "http://www.w3.org/1999/xlink";

    /// <summary>Creates an FB2 element. Null content items are ignored, so optional parts can be passed as they are.</summary>
    public static XElement El(string name, params object?[] content) => new(Fb2 + name, content);

    /// <summary>
    /// The id of a binary is the file name of the image path in the catalog: it is unique and a valid XML id.
    /// </summary>
    public static string BinaryId(string imagePath) => Path.GetFileName(imagePath);

    /// <summary>Creates an &lt;image&gt; element that points at the binary of the catalog image.</summary>
    public static XElement Image(string imagePath) =>
        El("image", new XAttribute(XLink + "href", "#" + BinaryId(imagePath)));
}
