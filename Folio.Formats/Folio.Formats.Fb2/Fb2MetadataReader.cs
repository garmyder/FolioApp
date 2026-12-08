// Folio.Formats.Fb2/Fb2MetadataReader.cs

using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Folio.Formats.Abstractions;
using Folio.Formats.Shared;

namespace Folio.Formats.Fb2;

/// <summary>
/// Reads FB2 metadata (title-info, publish-info, cover image). The book text is never parsed:
/// real-world &lt;body&gt; markup is frequently malformed and would fail an otherwise valid description.
/// </summary>
internal sealed partial class Fb2MetadataReader : IMetadataReader {
    // Block-level elements that carry annotation text.
    private static readonly HashSet<string> TextBlocks = ["p", "v", "subtitle", "text-author"];

    public async Task<FormatMetadata> ReadMetadataAsync(Stream content, string fileName, CancellationToken ct = default) {
        ct.ThrowIfCancellationRequested();

        var file = Fb2File.Open(content);
        var fragment = file.ReadDescriptionFragment()
                       ?? throw new InvalidDataException("The file has no <description> block to parse.");

        var root = await ParseAsync(fragment, ct);
        var description = Child(root, "description");
        var titleInfo = Child(description, "title-info");
        var publishInfo = Child(description, "publish-info");
        var sequence = Child(titleInfo, "sequence");
        var cover = ReadCover(file, titleInfo);

        return new FormatMetadata(
            Title: Text(Child(titleInfo, "book-title")),
            Authors: [.. Children(titleInfo, "author").Select(FormatAuthor).OfType<string>()],
            Genres: [.. Children(titleInfo, "genre").Select(Text).OfType<string>().Distinct()],
            Language: Text(Child(titleInfo, "lang")),
            SeriesName: AttributeValue(sequence, "name"),
            SeriesNumber: AttributeValue(sequence, "number"),
            Annotation: ReadAnnotation(Child(titleInfo, "annotation")),
            // publish-info/year is the real publication year; title-info/date (writing date) is only a fallback.
            Published: Text(Child(publishInfo, "year")) ?? ReadDate(Child(titleInfo, "date")),
            Isbn: Text(Child(publishInfo, "isbn")),
            CoverBytes: cover?.Data,
            CoverMimeType: cover is { } binary ? ResolveMimeType(binary) : null);
    }

    // ── Parsing ───────────────────────────────────────────────────────────

    private static async Task<XElement> ParseAsync(string fragment, CancellationToken ct) {
        // Undeclared prefixes (a common "l:href" without xmlns:l) resolve to XLink instead of failing the parse.
        var context = new XmlParserContext(null, new RelaxedXmlNamespaceManager(new NameTable()), null, XmlSpace.None);

        var settings = new XmlReaderSettings {
            Async = true,
            CheckCharacters = false,
            DtdProcessing = DtdProcessing.Ignore,
            IgnoreComments = true
        };

        using var stringReader = new StringReader(fragment);
        using var reader = XmlReader.Create(stringReader, settings, context);

        var document = await XDocument.LoadAsync(reader, LoadOptions.None, ct);
        return document.Root ?? throw new InvalidDataException("The description block has no root element.");
    }

    // ── Cover ─────────────────────────────────────────────────────────────

    private static Fb2Binary? ReadCover(Fb2File file, XElement? titleInfo) {
        var image = Child(Child(titleInfo, "coverpage"), "image");
        var href = image?.Attributes().FirstOrDefault(a => a.Name.LocalName == "href")?.Value.TrimStart('#');

        return string.IsNullOrEmpty(href) ? null : file.FindBinary(href);
    }

    // The signature wins over the declared type: converters routinely label PNG covers as image/jpeg.
    private static string ResolveMimeType(Fb2Binary binary) =>
        ImageMimeType.Sniff(binary.Data)
        ?? (binary.ContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true
            ? binary.ContentType.ToLowerInvariant()
            : "image/jpeg");

    // ── Authors / annotation / dates ──────────────────────────────────────

    // The host's AuthorNameParser reads "Last, First Middle"; a trailing comma marks a lone surname.
    private static string? FormatAuthor(XElement author) {
        var surname = Text(Child(author, "last-name")) ?? Text(Child(author, "nickname"));
        var given = string.Join(' ', new[] { Text(Child(author, "first-name")), Text(Child(author, "middle-name")) }.OfType<string>());

        return (surname, given) switch {
            (null, "") => null,
            (null, _) => given,
            (_, "") => $"{surname},",
            _ => $"{surname}, {given}"
        };
    }

    // One line per text block, so paragraphs survive but source indentation does not.
    private static string? ReadAnnotation(XElement? annotation) {
        if (annotation is null) return null;

        var lines = annotation.Descendants()
            .Where(e => TextBlocks.Contains(e.Name.LocalName))
            .Select(e => Text(e))
            .OfType<string>()
            .ToList();

        return lines.Count > 0 ? string.Join('\n', lines) : Text(annotation);
    }

    private static string? ReadDate(XElement? date) => AttributeValue(date, "value") ?? Text(date);

    // ── XML helpers (namespace-agnostic: some files omit the FB2 xmlns) ───

    private static XElement? Child(XElement? parent, string name) =>
        parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    private static IEnumerable<XElement> Children(XElement? parent, string name) =>
        parent?.Elements().Where(e => e.Name.LocalName == name) ?? [];

    private static string? AttributeValue(XElement? element, string name) =>
        NullIfEmpty(element?.Attribute(name)?.Value.Trim());

    private static string? Text(XElement? element) =>
        element is null ? null : NullIfEmpty(Whitespace().Replace(element.Value, " ").Trim());

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
