// Folio.Plugins.Opds/Feed/OpdsFeedParser.cs

using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Folio.Plugins.Opds.Feed;

/// <summary>Parses an OPDS 1.x (Atom) catalog document into the plugin's feed model.</summary>
public static partial class OpdsFeedParser {
    private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
    private static readonly XNamespace[] DcNamespaces = ["http://purl.org/dc/terms/", "http://purl.org/dc/elements/1.1/"];

    private const string SearchPlaceholder = "{searchTerms}";
    private const string SearchToken = "OPDSSEARCHTERMS";
    private const string OpdsRelPrefix = "http://opds-spec.org/";
    private const string AcquisitionRelPrefix = "http://opds-spec.org/acquisition";

    private static readonly string[] CoverRels = ["http://opds-spec.org/image", "x-stanza-cover-image"];

    private static readonly string[] ThumbnailRels =
        ["http://opds-spec.org/thumbnail", "http://opds-spec.org/image/thumbnail", "x-stanza-cover-image-thumbnail"];

    /// <summary>Reads a catalog page; relative addresses are resolved against feedUri (the address the page came from).</summary>
    public static OpdsFeed Parse(Stream stream, Uri feedUri) {
        // CheckCharacters is off: catalogs sometimes contain stray control characters that are harmless for us.
        using var reader = XmlReader.Create(stream, new XmlReaderSettings {
            CheckCharacters = false,
            DtdProcessing = DtdProcessing.Prohibit
        });

        var root = XDocument.Load(reader).Root
            ?? throw new FormatException("The OPDS document is empty.");

        if (root.Name != Atom + "feed")
            throw new FormatException($"Not an OPDS feed: the root element is '{root.Name.LocalName}'.");

        var links = ReadLinks(root, feedUri);

        return new OpdsFeed(
            Title: ((string?)root.Element(Atom + "title"))?.Trim() ?? string.Empty,
            Entries: root.Elements(Atom + "entry").Select(e => ParseEntry(e, feedUri)).ToList(),
            NextUrl: links.FirstOrDefault(l => l.Rel == "next")?.Href,
            SearchTemplate: ReadSearchTemplate(root, feedUri));
    }

    private static OpdsEntry ParseEntry(XElement entry, Uri baseUri) {
        var links = ReadLinks(entry, baseUri);

        var downloads = links
            .Where(l => l.Rel?.StartsWith(AcquisitionRelPrefix, StringComparison.Ordinal) == true)
            .Select(ToDownload)
            .OfType<OpdsDownload>()
            .ToList();

        var navigation = links.FirstOrDefault(IsNavigation);

        // Order matters: a book also carries "related" feeds, and an author card has an HTML "acquisition" page
        // that is not a book (its type is not importable, so it never becomes a download).
        var kind = downloads.Count > 0 ? OpdsEntryKind.Book
            : navigation is not null ? OpdsEntryKind.Navigation
            : OpdsEntryKind.Info;

        var cover = FindImage(links, CoverRels);
        var thumbnail = FindImage(links, ThumbnailRels);

        return new OpdsEntry {
            Id = ((string?)entry.Element(Atom + "id"))?.Trim() ?? string.Empty,
            Title = ((string?)entry.Element(Atom + "title"))?.Trim() ?? string.Empty,
            Kind = kind,
            Authors = entry.Elements(Atom + "author")
                .Select(a => ((string?)a.Element(Atom + "name"))?.Trim())
                .Where(name => !string.IsNullOrEmpty(name))
                .ToList()!,
            Summary = ReadSummary(entry),
            Language = ReadDc(entry, "language"),
            Issued = ReadDc(entry, "issued") ?? ReadDc(entry, "date"),
            Categories = entry.Elements(Atom + "category")
                .Select(c => ((string?)c.Attribute("label") ?? (string?)c.Attribute("term"))?.Trim())
                .Where(name => !string.IsNullOrEmpty(name))
                .ToList()!,
            NavigationUrl = navigation?.Href,
            CoverUrl = cover ?? thumbnail,
            ThumbnailUrl = thumbnail ?? cover,
            Downloads = downloads,
            RelatedLinks = links.Where(l => IsAtom(l.Type) && !IsNavigation(l)).ToList()
        };
    }

    private static OpdsDownload? ToDownload(OpdsLink link) =>
        OpdsFormats.TryGet(link.Type, out var format) ? new OpdsDownload(link.Href, format) : null;

    // A folder link: an Atom feed with no rel, "subsection", or an OPDS-defined rel such as sort/new.
    private static bool IsNavigation(OpdsLink link) =>
        IsAtom(link.Type)
        && (string.IsNullOrEmpty(link.Rel)
            || link.Rel == "subsection"
            || link.Rel.StartsWith(OpdsRelPrefix, StringComparison.Ordinal));

    private static bool IsAtom(string? type) =>
        type?.StartsWith("application/atom+xml", StringComparison.OrdinalIgnoreCase) == true;

    private static Uri? FindImage(List<OpdsLink> links, string[] rels) =>
        links.FirstOrDefault(l => l.Rel is not null && rels.Contains(l.Rel))?.Href;

    private static OpdsLink? ToLink(XElement element, Uri baseUri) =>
        (string?)element.Attribute("href") is { Length: > 0 } href && Uri.TryCreate(baseUri, href, out var uri)
            ? new OpdsLink(uri, (string?)element.Attribute("rel"), (string?)element.Attribute("type"), (string?)element.Attribute("title"))
            : null;

    private static List<OpdsLink> ReadLinks(XElement parent, Uri baseUri) =>
        parent.Elements(Atom + "link").Select(l => ToLink(l, baseUri)).OfType<OpdsLink>().ToList();

    // The {searchTerms} placeholder is swapped for a token while the address is resolved,
    // because Uri would percent-encode the braces.
    private static string? ReadSearchTemplate(XElement feed, Uri baseUri) {
        var href = feed.Elements(Atom + "link")
            .Where(l => (string?)l.Attribute("rel") == "search" && IsAtom((string?)l.Attribute("type")))
            .Select(l => (string?)l.Attribute("href"))
            .FirstOrDefault(h => h?.Contains(SearchPlaceholder) == true);

        return href is not null && Uri.TryCreate(baseUri, href.Replace(SearchPlaceholder, SearchToken), out var uri)
            ? uri.AbsoluteUri.Replace(SearchToken, SearchPlaceholder)
            : null;
    }

    private static string? ReadDc(XElement entry, string name) =>
        DcNamespaces
            .Select(ns => ((string?)entry.Element(ns + name))?.Trim())
            .FirstOrDefault(value => !string.IsNullOrEmpty(value));

    // Atom content may be plain text, escaped HTML ("html", and "text/html" used by Flibusta) or inline XHTML.
    private static string ReadSummary(XElement entry) {
        var content = entry.Element(Atom + "content") ?? entry.Element(Atom + "summary");
        if (content is null) return string.Empty;

        var type = (string?)content.Attribute("type") ?? "text";
        if (!type.Contains("html", StringComparison.OrdinalIgnoreCase))
            return Tidy(StripForumTags(content.Value));

        var markup = type.Equals("xhtml", StringComparison.OrdinalIgnoreCase)
            ? string.Concat(content.Nodes())
            : content.Value;

        return HtmlToText(markup);
    }

    /// <summary>Converts the simple HTML of catalog descriptions to text: block ends become line breaks, tags are dropped.</summary>
    private static string HtmlToText(string html) {
        var text = AnyTag().Replace(LineBreakTag().Replace(html, "\n"), string.Empty);
        text = WebUtility.HtmlDecode(text).Replace('\u00A0', ' ');
        return Tidy(StripForumTags(text));
    }

    /// <summary>
    /// Removes the forum (BBCode) markup that some catalogs, Flibusta among them, leave in descriptions:
    /// pictures and rules disappear, formatting tags are unwrapped, and a collapsible section
    /// ("[colapse title=...]...[/colapse]") keeps its content under its title. Other brackets, such as "[1]", stay.
    /// </summary>
    private static string StripForumTags(string text) {
        text = ImageTag().Replace(text, string.Empty);
        text = CollapseOpenTag().Replace(text, match => SectionHeading(match.Groups["attrs"].Value));
        text = CollapseCloseTag().Replace(text, "\n");
        text = BreakTag().Replace(text, "\n");
        text = ListItemTag().Replace(text, "• ");
        return FormattingTag().Replace(text, string.Empty);
    }

    // [colapse colapsed title="Contents"] becomes the line "Contents:" after a blank line, with the section right
    // below it (the tag's own surrounding whitespace is consumed by the pattern); without a title it is a line break.
    private static string SectionHeading(string attributes) =>
        TitleAttribute().Match(attributes) is { Success: true } title
            ? $"\n\n{title.Groups["title"].Value.Trim().TrimEnd(':')}:\n"
            : "\n";

    // Line breaks around the markup are tidied up here: no trailing spaces, at most one blank line in a row.
    private static string Tidy(string text) =>
        BlankLines().Replace(SpacesAroundBreak().Replace(text.Replace("\r", string.Empty), "\n"), "\n\n").Trim();

    [GeneratedRegex(@"<\s*(br\s*/?|/p|/div|/li|/h\d)\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakTag();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"[ \t]*\n[ \t]*")]
    private static partial Regex SpacesAroundBreak();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex BlankLines();

    // "colapse" is how Flibusta spells it.
    [GeneratedRegex(@"\s*\[(?:colapse|collapse|spoiler|hide)\b(?<attrs>[^\]]*)\]\s*", RegexOptions.IgnoreCase)]
    private static partial Regex CollapseOpenTag();

    [GeneratedRegex(@"\[/(?:colapse|collapse|spoiler|hide)\]", RegexOptions.IgnoreCase)]
    private static partial Regex CollapseCloseTag();

    [GeneratedRegex(@"\[img(?:\s[^\]]*)?\].*?\[/img\]", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ImageTag();

    [GeneratedRegex(@"\[(?:hr|br)\s*/?\]", RegexOptions.IgnoreCase)]
    private static partial Regex BreakTag();

    [GeneratedRegex(@"\[\*\]")]
    private static partial Regex ListItemTag();

    [GeneratedRegex(@"\[/?(?:b|i|u|s|center|left|right|size|color|font|quote|code|url|email|list)(?:[=\s][^\]]*)?\]", RegexOptions.IgnoreCase)]
    private static partial Regex FormattingTag();

    [GeneratedRegex(@"title\s*=\s*[""'](?<title>[^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex TitleAttribute();
}
