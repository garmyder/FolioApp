// Folio.Formats/Shared/Epub/EpubTocReader.cs

using System.Xml.Linq;
using Folio.Formats.Shared.Markup;
using static Folio.Formats.Shared.TextNormalizer;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Shared.Epub;

internal static class EpubTocReader {
    /// <summary>Reads the table of contents: the EPUB 3 navigation document first, the NCX as a fallback.</summary>
    public static IReadOnlyList<RawTocEntry> Read(EpubArchive archive, EpubPackage package) {
        if (package.NavigationPath is { } navPath && archive.ReadXml(navPath)?.Root is { } nav) {
            var fromNavigation = ReadNavigation(nav, navPath);
            if (fromNavigation.Count > 0) return fromNavigation;
        }

        if (package.NcxPath is { } ncxPath && archive.ReadXml(ncxPath)?.Root is { } ncx)
            return ReadNcx(Child(ncx, "navMap"), ncxPath);

        return [];
    }

    private static List<RawTocEntry> ReadNcx(XElement? parent, string ncxPath) =>
        Children(parent, "navPoint").Select(point => {
            var (path, fragment) = Resolve(ncxPath, Child(point, "content")?.Attribute("src")?.Value);
            var title = Label(Child(Child(point, "navLabel"), "text"));
            return new RawTocEntry(title, path, fragment, ReadNcx(point, ncxPath));
        }).ToList();

    private static List<RawTocEntry> ReadNavigation(XElement root, string navPath) {
        var navs = root.Descendants().Where(e => Local(e) == "nav").ToList();
        var toc = navs.FirstOrDefault(n => n.Attributes()
                .Any(a => a.Name.LocalName == "type" && a.Value.Split(' ').Contains("toc")))
            ?? navs.FirstOrDefault();

        return ReadList(Child(toc, "ol"), navPath);
    }

    private static List<RawTocEntry> ReadList(XElement? list, string navPath) =>
        Children(list, "li").Select(item => {
            var link = Child(item, "a") ?? Child(item, "span");
            var (path, fragment) = Resolve(navPath, link?.Attribute("href")?.Value);
            return new RawTocEntry(Label(link), path, fragment, ReadList(Child(item, "ol"), navPath));
        }).ToList();

    private static (string Path, string? Fragment) Resolve(string documentPath, string? href) =>
        string.IsNullOrWhiteSpace(href) ? (string.Empty, null) : ArchivePaths.ResolveHref(documentPath, href);

    private static string Label(XElement? element) => element is null ? string.Empty : Collapse(element.Value).Trim();
}
