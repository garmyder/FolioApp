// Folio.Formats.Fb2/Epub/EpubXml.cs

using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Folio.Formats.Fb2.Epub;

/// <summary>XML vocabulary and serialization helpers shared by the EPUB writer and the XHTML renderer.</summary>
internal static class EpubXml {
    public const string NotesPath = "notes.xhtml";

    public static readonly XNamespace Xhtml = "http://www.w3.org/1999/xhtml";
    public static readonly XNamespace Ops = "http://www.idpf.org/2007/ops";
    public static readonly XNamespace Opf = "http://www.idpf.org/2007/opf";
    public static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    public static readonly XNamespace Ncx = "http://www.daisy.org/z3986/2005/ncx/";
    public static readonly XNamespace Container = "urn:oasis:names:tc:opendocument:xmlns:container";

    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    /// <summary>
    /// Creates an XHTML element. An element without content still gets an empty text node,
    /// so it is written as &lt;p&gt;&lt;/p&gt; and not in the self-closing form that HTML parsers misread.
    /// </summary>
    public static XElement Html(string name, params object?[] content) {
        var element = new XElement(Xhtml + name, content);
        if (element.IsEmpty) element.Value = string.Empty;

        return element;
    }

    /// <summary>Removes the characters that XML 1.0 forbids: FB2 files are parsed leniently and may contain them.</summary>
    public static string Clean(string text) =>
        text.All(IsPlainChar) ? text : string.Concat(text.EnumerateRunes().Where(IsXmlRune));

    /// <summary>Serializes with a declaration but without a BOM and without indentation (whitespace is significant between inline elements).</summary>
    public static byte[] ToBytes(XDocument document) {
        using var buffer = new MemoryStream();
        using (var writer = XmlWriter.Create(buffer, new XmlWriterSettings { Encoding = Utf8WithoutBom, Indent = false }))
            document.Save(writer);

        return buffer.ToArray();
    }

    private static bool IsPlainChar(char c) => c is (>= ' ' and < '\uD800') or (>= '\uE000' and <= '\uFFFD');

    private static bool IsXmlRune(Rune rune) =>
        rune.Value is 0x9 or 0xA or 0xD or (>= 0x20 and <= 0xD7FF) or (>= 0xE000 and <= 0xFFFD) or (>= 0x10000 and <= 0x10FFFF);

    /// <summary>Creates an image element; it has no content, so it is written in the self-closing form.</summary>
    public static XElement Img(string path, string? cssClass = null) {
        var image = new XElement(Xhtml + "img", new XAttribute("src", path), new XAttribute("alt", string.Empty));
        if (cssClass is not null) image.SetAttributeValue("class", cssClass);

        return image;
    }
}
