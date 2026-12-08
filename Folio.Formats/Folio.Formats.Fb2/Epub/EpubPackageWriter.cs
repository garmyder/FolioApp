// Folio.Formats.Fb2/Epub/EpubPackageWriter.cs

using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Fb2.Epub.EpubXml;

namespace Folio.Formats.Fb2.Epub;

/// <summary>Writes a book as an EPUB 3 package that also carries an NCX table of contents for EPUB 2 readers.</summary>
internal static class EpubPackageWriter {
    private const string PackageDirectory = "OEBPS/";
    private const string PackagePath = "content.opf";
    private const string StylesheetPath = "style.css";
    private const string NavigationPath = "nav.xhtml";
    private const string NcxPath = "toc.ncx";
    private const string XhtmlType = "application/xhtml+xml";

    // Pages outside the reading order (notes) are reachable through links only.
    private sealed record PageFile(string Path, XDocument Document, bool Linear = true);

    public static void Write(FormatMetadata metadata, BookContent content, Stream destination) {
        var title = string.IsNullOrWhiteSpace(metadata.Title) ? content.Title : metadata.Title.Trim();
        var language = Clean(FirstNonBlank(metadata.Language, content.Language) ?? "und");
        var bookId = $"urn:uuid:{Guid.NewGuid()}";

        var images = new ImageCatalog(content.Resources);
        var notes = new NoteCatalog(content.Notes);
        var renderer = new XhtmlRenderer(images, notes);

        // The cover travels in the package metadata only: the Kindle Publishing Guidelines forbid an HTML
        // cover page in the spine (rule R4.2.4). FB2 puts the cover first in the title page, so it is
        // dropped there, and the title page starts at its heading, as the Folio reader expects.
        var (cover, coverIsLeading) = images.AddCover(metadata.CoverBytes, content.Chapters[0].Blocks);

        // Rendering discovers the images and notes that the package has to carry, so it precedes the notes page.
        var pages = content.Chapters
            .Select((chapter, index) => {
                var blocks = index == 0 && coverIsLeading ? chapter.Blocks.Skip(1) : chapter.Blocks;
                return new PageFile(ChapterPath(index), CreatePage(chapter.Title, language, renderer.RenderBlocks(blocks)));
            })
            .ToList();

        // Notes are auxiliary content: reachable through links, but outside the reading order.
        if (notes.Items.Count > 0)
            pages.Add(new PageFile(NotesPath, CreatePage(title, language, [NotesList(notes.Items)]), Linear: false));

        IReadOnlyList<TocEntry> toc = content.Toc;
        if (toc.Count == 0)
            toc = [.. content.Chapters.Select((chapter, index) => new TocEntry(chapter.Title, index, []))];

        using var zip = new ZipArchive(destination, ZipArchiveMode.Create, leaveOpen: true);

        // The container format requires "mimetype" to be the first entry and to be stored uncompressed.
        AddEntry(zip, "mimetype", "application/epub+zip"u8, CompressionLevel.NoCompression);
        AddXml(zip, "META-INF/container.xml", ContainerDocument());
        AddXml(zip, PackageDirectory + PackagePath, PackageDocument(title, language, bookId, metadata, pages, images.Items, cover));
        AddXml(zip, PackageDirectory + NavigationPath, NavigationDocument(title, language, toc));
        AddXml(zip, PackageDirectory + NcxPath, NcxDocument(title, language, bookId, toc));
        AddEntry(zip, PackageDirectory + StylesheetPath, Encoding.UTF8.GetBytes(Stylesheet));

        foreach (var page in pages)
            AddXml(zip, PackageDirectory + page.Path, page.Document);

        // Images are already compressed.
        foreach (var image in images.Items)
            AddEntry(zip, PackageDirectory + image.Path, image.Data, CompressionLevel.NoCompression);
    }

    // ── Documents ────────────────────────────────────────────────────────

    private static XDocument ContainerDocument() =>
        new(new XElement(Container + "container",
            new XAttribute("version", "1.0"),
            new XElement(Container + "rootfiles",
                new XElement(Container + "rootfile",
                    new XAttribute("full-path", PackageDirectory + PackagePath),
                    new XAttribute("media-type", "application/oebps-package+xml")))));

    private static XDocument PackageDocument(
        string title, string language, string bookId, FormatMetadata metadata,
        IReadOnlyList<PageFile> pages, IReadOnlyList<EpubImage> images, EpubImage? cover) =>
        new(new XElement(Opf + "package",
            new XAttribute("version", "3.0"),
            new XAttribute("unique-identifier", "book-id"),
            new XAttribute(XNamespace.Xml + "lang", language),
            MetadataElement(title, language, bookId, metadata, cover),
            new XElement(Opf + "manifest",
                Item(NcxPath, "application/x-dtbncx+xml"),
                Item(NavigationPath, XhtmlType, "nav"),
                Item(StylesheetPath, "text/css"),
                pages.Select(page => Item(page.Path, XhtmlType)),
                images.Select(image => Item(image.Path, image.MediaType, ReferenceEquals(image, cover) ? "cover-image" : null))),
            new XElement(Opf + "spine",
                new XAttribute("toc", IdOf(NcxPath)),
                pages.Select(page => ItemRef(page)))));

    private static XElement MetadataElement(
        string title, string language, string bookId, FormatMetadata metadata, EpubImage? cover) =>
        new(Opf + "metadata",
            new XAttribute(XNamespace.Xmlns + "dc", Dc),
            new XElement(Dc + "identifier", new XAttribute("id", "book-id"), bookId),
            DcText("title", title),
            metadata.Authors.Select(author => DcText("creator", author)),
            DcText("language", language),
            metadata.Genres.Select(genre => DcText("subject", genre)),
            metadata.Annotation is { Length: > 0 } annotation ? DcText("description", annotation) : null,
            Year(metadata.Published) is { } year ? DcText("date", year) : null,
            metadata.Isbn is { Length: > 0 } isbn ? DcText("identifier", $"urn:isbn:{isbn}") : null,
            SeriesElements(metadata),
            PropertyMeta("dcterms:modified", DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)),
            cover is null ? null : NameMeta("cover", IdOf(cover.Path)));

    // Both conventions are written: Calibre's for EPUB 2 readers and the collection metadata of EPUB 3.
    private static IEnumerable<XElement> SeriesElements(FormatMetadata metadata) {
        if (string.IsNullOrWhiteSpace(metadata.SeriesName)) yield break;

        var name = metadata.SeriesName.Trim();
        yield return NameMeta("calibre:series", name);
        yield return PropertyMeta("belongs-to-collection", name, id: "series");
        yield return PropertyMeta("collection-type", "series", refines: "#series");

        if (string.IsNullOrWhiteSpace(metadata.SeriesNumber)) yield break;

        var number = metadata.SeriesNumber.Trim();
        yield return NameMeta("calibre:series_index", number);
        yield return PropertyMeta("group-position", number, refines: "#series");
    }

    private static XDocument NavigationDocument(string title, string language, IReadOnlyList<TocEntry> toc) =>
        CreatePage(title, language, [Html("nav", new XAttribute(Ops + "type", "toc"), NavList(toc))]);

    private static XElement NavList(IEnumerable<TocEntry> entries) =>
        Html("ol", entries.Select(entry => Html("li",
            Html("a", new XAttribute("href", ChapterPath(entry.ChapterIndex)), Clean(entry.Title)),
            entry.Children.Count > 0 ? NavList(entry.Children) : null)).ToList());

    private static XDocument NcxDocument(string title, string language, string bookId, IReadOnlyList<TocEntry> toc) {
        var order = 0;

        // The play order follows the document order: a parent is numbered before its children.
        XElement NavPoint(TocEntry entry) {
            var number = ++order;

            return new XElement(Ncx + "navPoint",
                new XAttribute("id", $"navpoint-{number}"),
                new XAttribute("playOrder", number),
                new XElement(Ncx + "navLabel", new XElement(Ncx + "text", Clean(entry.Title))),
                new XElement(Ncx + "content", new XAttribute("src", ChapterPath(entry.ChapterIndex))),
                entry.Children.Select(NavPoint).ToList());
        }

        static int Depth(IReadOnlyList<TocEntry> entries) =>
            entries.Count == 0 ? 0 : 1 + entries.Max(entry => Depth(entry.Children));

        static XElement HeadMeta(string name, string content) =>
            new(Ncx + "meta", new XAttribute("name", name), new XAttribute("content", content));

        return new XDocument(new XElement(Ncx + "ncx",
            new XAttribute("version", "2005-1"),
            new XAttribute(XNamespace.Xml + "lang", language),
            new XElement(Ncx + "head",
                HeadMeta("dtb:uid", bookId),
                HeadMeta("dtb:depth", Depth(toc).ToString(CultureInfo.InvariantCulture)),
                HeadMeta("dtb:totalPageCount", "0"),
                HeadMeta("dtb:maxPageNumber", "0")),
            new XElement(Ncx + "docTitle", new XElement(Ncx + "text", Clean(title))),
            new XElement(Ncx + "navMap", toc.Select(NavPoint).ToList())));
    }

    private static XElement NotesList(IEnumerable<EpubNote> notes) =>
        Html("section", new XAttribute(Ops + "type", "footnotes"),
            notes.Select(note => Html("aside",
                new XAttribute("id", note.Id),
                new XAttribute(Ops + "type", "footnote"),
                Html("p", Clean(note.Text)))).ToList());

    private static XDocument CreatePage(string title, string language, IEnumerable<XElement> body) =>
        new(new XDocumentType("html", null, null, null),
            new XElement(Xhtml + "html",
                new XAttribute(XNamespace.Xmlns + "epub", Ops),
                new XAttribute(XNamespace.Xml + "lang", language),
                new XElement(Xhtml + "head",
                    Html("title", Clean(title)),
                    new XElement(Xhtml + "link",
                        new XAttribute("rel", "stylesheet"),
                        new XAttribute("type", "text/css"),
                        new XAttribute("href", StylesheetPath))),
                new XElement(Xhtml + "body", body)));

    // ── Small helpers ────────────────────────────────────────────────────

    private static string ChapterPath(int index) => $"chapter-{index + 1:D4}.xhtml";

    // File names in the package are unique, so a name without its extension makes a valid and stable manifest id.
    private static string IdOf(string path) => Path.GetFileNameWithoutExtension(path);

    private static XElement Item(string path, string mediaType, string? properties = null) {
        var item = new XElement(Opf + "item",
            new XAttribute("id", IdOf(path)),
            new XAttribute("href", path),
            new XAttribute("media-type", mediaType));
        if (properties is not null) item.SetAttributeValue("properties", properties);

        return item;
    }

    private static XElement DcText(string name, string value) => new(Dc + name, Clean(value));

    private static XElement NameMeta(string name, string content) =>
        new(Opf + "meta", new XAttribute("name", name), new XAttribute("content", Clean(content)));

    private static XElement PropertyMeta(string property, string value, string? refines = null, string? id = null) {
        var meta = new XElement(Opf + "meta", new XAttribute("property", property), Clean(value));
        if (refines is not null) meta.SetAttributeValue("refines", refines);
        if (id is not null) meta.SetAttributeValue("id", id);

        return meta;
    }

    // Only the year is written: the date of an FB2 book is free text and an invalid value would break the package.
    private static string? Year(string? published) =>
        published is { Length: >= 4 } text && text[..4].All(char.IsAsciiDigit) ? text[..4] : null;

    private static string? FirstNonBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static void AddXml(ZipArchive zip, string path, XDocument document) =>
        AddEntry(zip, path, ToBytes(document));

    private static void AddEntry(
        ZipArchive zip, string path, ReadOnlySpan<byte> data, CompressionLevel level = CompressionLevel.Optimal) {
        using var stream = zip.CreateEntry(path, level).Open();
        stream.Write(data);
    }

    private static XElement ItemRef(PageFile page) {
        var itemRef = new XElement(Opf + "itemref", new XAttribute("idref", IdOf(page.Path)));
        if (!page.Linear) itemRef.SetAttributeValue("linear", "no");

        return itemRef;
    }

    private const string Stylesheet = """
        body { margin: 0; line-height: 1.3; }
        p { margin: 0; text-indent: 1.5em; text-align: justify; }
        h1, h2, h3, h4, h5, h6 { margin: 1.5em 0 1em; text-align: center; text-indent: 0; page-break-after: avoid; }
        p.subtitle { margin: 1em 0; text-align: center; text-indent: 0; font-weight: bold; }
        p.text-author { text-align: right; text-indent: 0; font-style: italic; }
        p.empty-line { text-indent: 0; }
        blockquote.epigraph { margin: 1em 0 1em 20%; font-style: italic; }
        blockquote.cite { margin: 1em 1.5em; }
        div.poem { margin: 1em 0 1em 10%; }
        div.stanza { margin: 0 0 1em 0; }
        p.v { text-align: left; text-indent: 0; }
        div.image { margin: 1em 0; text-align: center; text-indent: 0; }
        img { max-width: 100%; }
        img.inline { vertical-align: middle; }
        a.noteref { vertical-align: super; font-size: 0.8em; text-decoration: none; }
        """;
}
