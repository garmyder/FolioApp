// Folio.Formats.Fb2/Writing/Fb2DescriptionBuilder.cs

using System.Globalization;
using System.Xml.Linq;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Fb2.Epub;
using static Folio.Formats.Fb2.Epub.EpubXml;
using static Folio.Formats.Fb2.Writing.Fb2Xml;

namespace Folio.Formats.Fb2.Writing;

/// <summary>Builds the &lt;description&gt; block of an FB2 file from the book metadata.</summary>
internal static class Fb2DescriptionBuilder {
    // The schema demands at least one genre, one author and a language.
    private const string UnknownGenre = "unknown";
    private const string UnknownAuthor = "Unknown";
    private const string UnknownLanguage = "und";
    private const string ProgramName = "Folio";

    public static XElement Build(FormatMetadata metadata, BookContent content, EpubImage? cover) =>
        El("description", TitleInfo(metadata, content, cover), DocumentInfo(), PublishInfo(metadata));

    // ── title-info ───────────────────────────────────────────────────────

    // The order of the children is fixed by the schema.
    private static XElement TitleInfo(FormatMetadata metadata, BookContent content, EpubImage? cover) {
        var title = string.IsNullOrWhiteSpace(metadata.Title) ? content.Title : metadata.Title.Trim();
        var authors = metadata.Authors.Select(ParseAuthor).OfType<XElement>().ToList();
        var genres = metadata.Genres.Select(genre => genre.Trim()).Where(IsGenreCode).Distinct().ToList();
        var language = new[] { metadata.Language, content.Language }.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        return El("title-info",
            (genres.Count > 0 ? genres : [UnknownGenre]).Select(genre => El("genre", genre)),
            authors.Count > 0 ? authors : [El("author", El("nickname", UnknownAuthor))],
            El("book-title", Clean(title)),
            Annotation(metadata.Annotation),
            cover is null ? null : El("coverpage", Image(cover.Path)),
            El("lang", Clean(language?.Trim() ?? UnknownLanguage)),
            Sequence(metadata));
    }

    // Subjects of other formats ("Science Fiction") are not FB2 genre codes ("sf"); only values that look like a code pass.
    private static bool IsGenreCode(string genre) =>
        genre.Length > 0
        && char.IsAsciiLetterLower(genre[0])
        && genre.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_');

    // The metadata keeps authors as "Last, First Middle"; a name without a comma is read as "First ... Last".
    private static XElement? ParseAuthor(string raw) {
        var name = raw.Trim();
        if (name.Length == 0) return null;

        string last;
        string given;
        var comma = name.IndexOf(',');
        if (comma >= 0) {
            last = name[..comma].Trim();
            given = name[(comma + 1)..].Trim();
        } else {
            var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1) return El("author", El("nickname", Clean(name)));

            last = words[^1];
            given = string.Join(' ', words[..^1]);
        }

        var givenWords = given.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (givenWords.Length == 0 && last.Length == 0) return null;

        return El("author",
            NamePart("first-name", givenWords.FirstOrDefault()),
            NamePart("middle-name", string.Join(' ', givenWords.Skip(1))),
            NamePart("last-name", last));
    }

    private static XElement? NamePart(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : El(name, Clean(value));

    // One line of the annotation per paragraph.
    private static XElement? Annotation(string? text) {
        var paragraphs = (text ?? string.Empty)
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => El("p", Clean(line)))
            .ToList();

        return paragraphs.Count > 0 ? El("annotation", paragraphs) : null;
    }

    private static XElement? Sequence(FormatMetadata metadata) {
        if (string.IsNullOrWhiteSpace(metadata.SeriesName)) return null;

        return El("sequence",
            new XAttribute("name", Clean(metadata.SeriesName.Trim())),
            SequenceNumber(metadata.SeriesNumber) is { } number ? new XAttribute("number", number) : null);
    }

    // The schema wants an integer, while EPUB tools write "1.0"; a fractional number is dropped.
    private static string? SequenceNumber(string? text) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) && number == decimal.Truncate(number)
            ? ((long)number).ToString(CultureInfo.InvariantCulture)
            : null;

    // ── document-info and publish-info ───────────────────────────────────

    private static XElement DocumentInfo() {
        var date = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return El("document-info",
            El("author", El("nickname", ProgramName)),
            El("program-used", ProgramName),
            El("date", new XAttribute("value", date), date),
            El("id", Guid.NewGuid().ToString("D")),
            El("version", "1.0"));
    }

    private static XElement? PublishInfo(FormatMetadata metadata) {
        var year = Year(metadata.Published);
        var isbn = metadata.Isbn?.Trim();
        if (year is null && string.IsNullOrEmpty(isbn)) return null;

        return El("publish-info",
            year is null ? null : El("year", year),
            string.IsNullOrEmpty(isbn) ? null : El("isbn", Clean(isbn)));
    }

    // The publication date comes in many shapes ("2019", "2019-05-01T..."); only the year is kept.
    private static string? Year(string? published) =>
        published?.Trim() is { Length: >= 4 } text && text[..4].All(char.IsAsciiDigit) ? text[..4] : null;
}
