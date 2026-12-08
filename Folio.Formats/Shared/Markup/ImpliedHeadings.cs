// Folio.Formats/Shared/Markup/ImpliedHeadings.cs

using System.Text.RegularExpressions;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Shared.TextNormalizer;

namespace Folio.Formats.Shared.Markup;

/// <summary>A heading found in the text of a book that has no usable table of contents.</summary>
/// <param name="Level">1 for a part, 2 for a chapter; <see cref="ImpliedHeadings.Standalone"/> for a prologue and the like.</param>
internal readonly record struct FoundHeading(int Level, string Title, string Path, string Anchor);

/// <summary>
/// Recovers the structure of a book whose table of contents says nothing, e.g. a PDF turned into an EPUB:
/// there the part titles are ordinary bold paragraphs ("Part 1"), no reader treats them as headings,
/// while the chapters may or may not be real headings.
/// </summary>
internal static partial class ImpliedHeadings {
    /// <summary>The level of a heading that never contains other ones (a prologue, an annotation).</summary>
    public const int Standalone = 0;

    private const int PartLevel = 1;
    private const int ChapterLevel = 2;

    // Deeper headings are sections of a chapter, too small for a table of contents entry.
    private const int MaxHeadingLevel = 3;

    // A title of this kind is a short line, so a bold sentence that merely starts with such a word is not taken for one.
    private const int MaxTitleLength = 60;
    private const int ParagraphHeadingLevel = 2;

    // Prefix of the anchors that mark recovered headings; real anchors of a document never start with it.
    private const string AnchorPrefix = "~heading-";

    /// <summary>
    /// True when the table of contents has no structure: it is empty or holds a single entry
    /// (generators such as Calibre add a lone "Start" entry to books that have none).
    /// </summary>
    public static bool IsMissing(IReadOnlyList<RawTocEntry> toc) => Count(toc) <= 1;

    /// <summary>
    /// Collects the headings of the segments and starts a new segment at each of them:
    /// a segment boundary is what makes a heading the start of a chapter.
    /// </summary>
    /// <param name="found">Receives the headings in reading order; the same list serves all documents of the book.</param>
    public static IReadOnlyList<MarkupDocumentConverter.Segment> Split(
        string documentPath, IReadOnlyList<MarkupDocumentConverter.Segment> segments, List<FoundHeading> found) {
        var result = new List<MarkupDocumentConverter.Segment>();

        foreach (var segment in segments) {
            var current = NewSegment(result, segment.AnchorIds);

            foreach (var block in segment.Blocks) {
                if (Recognize(block) is not var (heading, level, title)) {
                    current.Blocks.Add(block);
                    continue;
                }

                // Blank lines in front of a heading do not deserve a chapter of their own.
                if (current.Blocks.Any(existing => existing is not EmptyLineBlock))
                    current = NewSegment(result, []);

                var anchor = AnchorPrefix + found.Count;
                current.AnchorIds.Add(anchor);
                current.Blocks.Add(heading);
                found.Add(new FoundHeading(level, title, documentPath, anchor));
            }
        }

        return result;
    }

    /// <summary>
    /// Arranges the headings into a table of contents: a chapter belongs to the part before it,
    /// a standalone heading ends the part.
    /// </summary>
    public static IReadOnlyList<RawTocEntry> ToToc(IReadOnlyList<FoundHeading> found) {
        var roots = new List<TocNode>();
        var open = new List<TocNode>();

        foreach (var heading in found) {
            var node = new TocNode(heading);

            if (heading.Level == Standalone) {
                roots.Add(node);
                open.Clear();
                continue;
            }

            while (open.Count > 0 && open[^1].Heading.Level >= heading.Level)
                open.RemoveAt(open.Count - 1);

            (open.Count > 0 ? open[^1].Children : roots).Add(node);
            open.Add(node);
        }

        return [.. roots.Select(node => node.ToEntry())];
    }

    private sealed class TocNode(FoundHeading heading) {
        public FoundHeading Heading { get; } = heading;
        public List<TocNode> Children { get; } = [];

        public RawTocEntry ToEntry() =>
            new(Heading.Title, Heading.Path, Heading.Anchor, [.. Children.Select(child => child.ToEntry())]);
    }

    private static MarkupDocumentConverter.Segment NewSegment(
        List<MarkupDocumentConverter.Segment> result, IEnumerable<string> anchors) {
        var segment = new MarkupDocumentConverter.Segment();
        segment.AnchorIds.AddRange(anchors);
        result.Add(segment);

        return segment;
    }

    private static int Count(IEnumerable<RawTocEntry> entries) => entries.Sum(entry => 1 + Count(entry.Children));

    // ── Recognition ──────────────────────────────────────────────────────

    // Real headings are taken as they are; a bold paragraph that names a part of a book becomes one.
    private static (HeadingBlock Heading, int Level, string Title)? Recognize(ContentBlock block) {
        switch (block) {
            case HeadingBlock { Level: <= MaxHeadingLevel } heading when PlainText(heading.Inlines) is { Length: > 0 } title:
                return (heading, heading.Level, title);
            case ParagraphBlock paragraph when AllBold(paragraph.Inlines, bold: false):
                return FromBoldParagraph(paragraph);
            default:
                return null;
        }
    }

    private static (HeadingBlock, int, string)? FromBoldParagraph(ParagraphBlock paragraph) {
        var title = PlainText(paragraph.Inlines);
        if (title.Length is 0 or > MaxTitleLength || TitlePattern().Match(title) is not { Success: true } match) return null;

        var level = match.Groups["part"].Success ? PartLevel
            : match.Groups["chapter"].Success ? ChapterLevel
            : Standalone;

        // The bold is what made the line stand out; as a heading it gets the reader's own heading style instead.
        var heading = new HeadingBlock(ParagraphHeadingLevel, [.. paragraph.Inlines.SelectMany(inline => Unbold(inline))]);
        return (heading, level, title);
    }

    private static bool AllBold(IEnumerable<ContentInline> inlines, bool bold) =>
        inlines.All(inline => inline switch {
            TextRun run => bold || string.IsNullOrWhiteSpace(run.Text),
            StyledSpan span => AllBold(span.Children, bold || span.Style.HasFlag(InlineStyle.Strong)),
            LinkSpan link => AllBold(link.Children, bold),
            LineBreakInline => true,
            _ => false
        });

    private static IEnumerable<ContentInline> Unbold(ContentInline inline) {
        if (inline is not StyledSpan span) return [inline];

        var children = span.Children.SelectMany(child => Unbold(child)).ToList();
        var style = span.Style & ~InlineStyle.Strong;

        return style == InlineStyle.None ? children : [new StyledSpan(style, children)];
    }

    // Numbered parts ("Part 2", "Книга перша"), numbered chapters ("Chapter 3", "Розділ 12. Title")
    // and titles that stand alone ("Prologue", "Анотація").
    [GeneratedRegex(
        @"^(?:(?<part>(?:part|book|частина|часть|книга)\s+(?:\d+|[ivxlcdm]+|\p{L}+)(?:\s*[.:–—-]\s*\p{L}.{0,40})?)"
        + @"|(?<chapter>(?:chapter|глава|розділ|раздел)\s+(?:\d+|[ivxlcdm]+|\p{L}+)(?:\s*[.:–—-]\s*\p{L}.{0,40})?)"
        + @"|(?<standalone>(?:prologue|epilogue|preface|foreword|afterword|introduction|annotation|пролог|епілог|эпилог|вступ|передмова|предисловие|післямова|послесловие|анотація|аннотация)\s*[.:]?))$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TitlePattern();
}
