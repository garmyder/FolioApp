// Folio.Formats/Shared/Epub/EpubPackage.cs

using System.Xml.Linq;
using Folio.Formats.Shared.Markup;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Shared.Epub;

/// <summary>The parts of the OPF package document that the readers need: descriptive metadata and the structure of the book.</summary>
internal sealed record EpubPackage(
    string? Title,
    IReadOnlyList<string> Authors,
    IReadOnlyList<string> Subjects,
    string? Language,
    string? Description,
    string? Published,
    string? Isbn,
    string? SeriesName,
    string? SeriesNumber,
    IReadOnlyList<SpineItem> Spine,
    string? CoverImagePath,
    string? CoverMediaType,
    string? NcxPath,
    string? NavigationPath,
    string? TocPagePath,
    string? Publisher,
    IReadOnlyList<string> Contributors,
    string? Rights,
    IReadOnlyList<EpubManifestItem> Manifest) {

    /// <summary>The authors as one display string, for the content model.</summary>
    public string? Author => Authors.Count > 0 ? string.Join(", ", Authors) : null;

    public static EpubPackage Read(EpubArchive archive) {
        var opfPath = archive.FindPackagePath();
        var package = archive.ReadXml(opfPath)?.Root
            ?? throw new InvalidDataException("The EPUB package document is empty.");
        var metadata = Child(package, "metadata");
        var manifest = ReadManifest(package, opfPath);

        var spineElement = Child(package, "spine");
        var spine = new List<SpineItem>();
        foreach (var itemRef in Children(spineElement, "itemref")) {
            if (itemRef.Attribute("idref")?.Value is { } idRef && manifest.TryGetValue(idRef, out var entry))
                spine.Add(new SpineItem(entry.Path, itemRef.Attribute("linear")?.Value != "no"));
        }

        var cover = FindCover(manifest, metadata);
        if (cover is not null && !archive.Exists(cover.Path)) cover = null;

        var ncxId = spineElement?.Attribute("toc")?.Value;
        var ncx = ncxId is not null && manifest.TryGetValue(ncxId, out var byId)
            ? byId
            : manifest.Values.FirstOrDefault(i => i.MediaType == "application/x-dtbncx+xml");
        var navigation = manifest.Values.FirstOrDefault(i => i.HasProperty("nav"));

        var tocHref = Children(Child(package, "guide"), "reference")
            .FirstOrDefault(r => r.Attribute("type")?.Value == "toc")?.Attribute("href")?.Value;

        var (seriesName, seriesNumber) = ReadSeries(metadata);

        return new EpubPackage(
            Text(Child(metadata, "title")),
            Texts(metadata, "creator"),
            [.. Texts(metadata, "subject").Distinct()],
            Text(Child(metadata, "language")),
            Child(metadata, "description")?.Value,
            Text(Child(metadata, "date")),
            ReadIsbn(metadata),
            seriesName,
            seriesNumber,
            spine,
            cover?.Path,
            cover?.MediaType,
            ncx?.Path,
            navigation?.Path,
            tocHref is null ? null : ArchivePaths.Resolve(opfPath, tocHref),
            Text(Child(metadata, "publisher")),
            Texts(metadata, "contributor"),
            Text(Child(metadata, "rights")),
            [.. manifest.Values]);
    }

    private static Dictionary<string, EpubManifestItem> ReadManifest(XElement package, string opfPath) {
        var manifest = new Dictionary<string, EpubManifestItem>();

        foreach (var element in Children(Child(package, "manifest"), "item")) {
            var id = element.Attribute("id")?.Value;
            var href = element.Attribute("href")?.Value;
            if (id is null || href is null) continue;

            // The href is relative to the OPF's own location inside the archive.
            manifest[id] = new EpubManifestItem(
                id,
                ArchivePaths.Resolve(opfPath, href),
                element.Attribute("media-type")?.Value ?? string.Empty,
                element.Attribute("properties")?.Value ?? string.Empty);
        }

        return manifest;
    }

    // EPUB 2 / Calibre: <meta name="cover" content="{item-id}"/> (skipped when it points at an XHTML cover page);
    // EPUB 3: <item properties="cover-image"/>.
    private static EpubManifestItem? FindCover(Dictionary<string, EpubManifestItem> manifest, XElement? metadata) {
        var coverId = Children(metadata, "meta")
            .Where(m => AttributeValue(m, "name") == "cover")
            .Select(m => AttributeValue(m, "content"))
            .FirstOrDefault();

        if (coverId is not null && manifest.TryGetValue(coverId, out var byMeta) && byMeta.IsImage)
            return byMeta;

        return manifest.Values.FirstOrDefault(i => i.HasProperty("cover-image"));
    }

    // Two conventions: <dc:identifier opf:scheme="ISBN"> (EPUB 2) and <dc:identifier>urn:isbn:...</dc:identifier> (EPUB 3).
    private static string? ReadIsbn(XElement? metadata) {
        const string urnPrefix = "urn:isbn:";

        foreach (var identifier in Children(metadata, "identifier")) {
            var value = identifier.Value.Trim();

            if (string.Equals(AttributeValue(identifier, "scheme"), "ISBN", StringComparison.OrdinalIgnoreCase))
                return NullIfEmpty(value);
            if (value.StartsWith(urnPrefix, StringComparison.OrdinalIgnoreCase))
                return NullIfEmpty(value[urnPrefix.Length..].Trim());
        }

        return null;
    }

    private static (string? Name, string? Number) ReadSeries(XElement? metadata) {
        var metas = Children(metadata, "meta").ToList();

        // Calibre: <meta name="calibre:series" content="..."/> and <meta name="calibre:series_index" content="1.0"/>.
        var name = ContentOf(metas, "calibre:series");
        if (name is not null)
            return (name, TrimZeroFraction(ContentOf(metas, "calibre:series_index")));

        // EPUB 3: <meta property="belongs-to-collection" id="c1">Name</meta>,
        // with its position in <meta refines="#c1" property="group-position">1</meta>.
        var collection = metas.FirstOrDefault(m => AttributeValue(m, "property") == "belongs-to-collection");
        if (collection is null) return (null, null);

        var id = AttributeValue(collection, "id");
        var position = metas.FirstOrDefault(m =>
            AttributeValue(m, "property") == "group-position"
            && (id is null || AttributeValue(m, "refines") == "#" + id));

        return (Text(collection), TrimZeroFraction(Text(position)));
    }

    private static string? ContentOf(IEnumerable<XElement> metas, string name) =>
        NullIfEmpty(metas.FirstOrDefault(m => AttributeValue(m, "name") == name) is { } meta
            ? AttributeValue(meta, "content")?.Trim()
            : null);

    // Calibre writes series indexes as "1.0"; the library keeps "1" like every other format.
    private static string? TrimZeroFraction(string? number) =>
        number is not null && number.EndsWith(".0", StringComparison.Ordinal) ? number[..^2] : number;

    private static List<string> Texts(XElement? parent, string name) =>
        Children(parent, name).Select(e => e.Value.Trim()).Where(value => value.Length > 0).ToList();

    private static string? Text(XElement? element) => NullIfEmpty(element?.Value.Trim());

    private static string? NullIfEmpty(string? text) => string.IsNullOrEmpty(text) ? null : text;
}
