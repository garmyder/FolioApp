// Folio.Formats.Mobi/Kf8/Kf8Source.cs

using System.Xml.Linq;
using Folio.Formats.Mobi.Text;
using Folio.Formats.Shared;
using Folio.Formats.Shared.Markup;

namespace Folio.Formats.Mobi.Kf8;

/// <summary>
/// The documents and images of a KF8 book as a <see cref="IMarkupSource"/>: documents are named part0001.xhtml, ...
/// and images res/0007.jpg, ..., so that relative references inside the markup resolve like in an EPUB.
/// </summary>
/// <param name="positionLinks">The new reference ("part0003.xhtml#n_1") of every "kindle:pos" reference of the book.</param>
internal sealed class Kf8Source(
    IReadOnlyList<ReadOnlyMemory<byte>> parts,
    int codepage,
    IReadOnlyDictionary<int, MobiResource> resources,
    IReadOnlyDictionary<string, string> positionLinks) : IMarkupSource {
    private const string PartPrefix = "part";
    private const string PartSuffix = ".xhtml";
    private const string ResourcePrefix = "res/";

    public static string PartPath(int index) => $"{PartPrefix}{index + 1:D4}{PartSuffix}";

    public static string ResourcePath(MobiResource resource) => $"{ResourcePrefix}{resource.Index:D4}{Extension(resource.Kind)}";

    public bool Exists(string path) => TryPart(path, out _) || TryResource(path, out _);

    public XDocument? ReadXml(string path) {
        if (!TryPart(path, out var index)) return null;

        var document = XmlDocuments.Parse(MobiText.Decode(parts[index].Span, codepage));
        RewriteReferences(document);
        return document;
    }

    public byte[]? GetResource(string id) =>
        TryResource(id, out var resource) ? resource.Data.ToArray() : null;

    // KF8 references are not file names: "kindle:embed:0007?mime=image/jpeg" becomes the path of the image and
    // "kindle:pos:fid:004M:off:0000000067" the document and element it points at, which the converter resolves like any other link.
    private void RewriteReferences(XDocument document) {
        var references = document.Descendants().Attributes()
            .Where(attribute => attribute.Value.StartsWith(Kf8Links.Scheme, StringComparison.Ordinal))
            .ToList();

        foreach (var attribute in references) {
            if (Kf8Links.ParseEmbed(attribute.Value) is { } index) {
                if (resources.TryGetValue(index, out var resource))
                    attribute.Value = ResourcePath(resource);
            } else if (positionLinks.TryGetValue(attribute.Value, out var target)) {
                attribute.Value = target;
            }
        }
    }

    private bool TryPart(string path, out int index) {
        index = -1;
        if (!path.StartsWith(PartPrefix, StringComparison.Ordinal) || !path.EndsWith(PartSuffix, StringComparison.Ordinal))
            return false;

        var number = path.AsSpan(PartPrefix.Length, path.Length - PartPrefix.Length - PartSuffix.Length);
        if (!int.TryParse(number, out var oneBased) || oneBased < 1 || oneBased > parts.Count) return false;

        index = oneBased - 1;
        return true;
    }

    private bool TryResource(string path, out MobiResource resource) {
        resource = null!;
        if (!path.StartsWith(ResourcePrefix, StringComparison.Ordinal)) return false;

        var name = path.AsSpan(ResourcePrefix.Length);
        var dot = name.IndexOf('.');
        return int.TryParse(dot >= 0 ? name[..dot] : name, out var index) && resources.TryGetValue(index, out resource!);
    }

    private static string Extension(ImageKind kind) => kind switch {
        ImageKind.Jpeg => ".jpg",
        ImageKind.Png => ".png",
        ImageKind.Gif => ".gif",
        _ => ".bmp"
    };
}
