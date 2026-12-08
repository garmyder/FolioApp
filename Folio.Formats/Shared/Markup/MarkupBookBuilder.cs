// Folio.Formats/Shared/Markup/MarkupBookBuilder.cs

using System.Net;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Shared.ChapterSlicer;
using static Folio.Formats.Shared.TextNormalizer;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Shared.Markup;

/// <summary>
/// Builds the format-independent content of a book from its XHTML documents: spine documents become chapters,
/// the table of contents is resolved to chapters and footnotes are collected. Knows nothing about the container.
/// </summary>
internal static class MarkupBookBuilder {
    private const string FrontMatterTitle = "Title page";
    private const string AnnotationTitle = "Annotation";
    private const string UntitledSection = "(untitled)";
    private const int MaxNoteLength = 1_500;

    private static readonly Regex ParagraphMarkup = new(@"</p\s*>|<br\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex AnyTag = new(@"<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex BlankLine = new(@"\n\s*\n", RegexOptions.Compiled);

    public static BookContent Build(IMarkupSource source, MarkupBook book, string fileName, CancellationToken ct) {
        var rawToc = book.Toc;
        var splitIds = FragmentsByDocument(rawToc);

        var skipped = new HashSet<string>(book.SkippedPaths, StringComparer.OrdinalIgnoreCase);
        var noteKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Documents are converted first: the front matter depends on whether the book brings its own title page.
        var documents = new List<(string Path, IReadOnlyList<MarkupDocumentConverter.Segment> Segments)>();
        foreach (var item in book.Spine) {
            ct.ThrowIfCancellationRequested();
            if (!item.Linear || skipped.Contains(item.Path)) continue;

            var segments = ConvertDocument(source, item.Path, splitIds, noteKeys);
            if (segments is null || IsCoverPage(segments, book.CoverImagePath)) continue;

            documents.Add((item.Path, segments));
        }

        if (documents.All(d => d.Segments.All(s => s.Blocks.Count == 0)))
            throw new InvalidDataException("The book contains no readable text.");

        // A table of contents without structure (none, or a lone "Start") is replaced by the headings found in the text.
        if (ImpliedHeadings.IsMissing(rawToc)) {
            var found = new List<FoundHeading>();
            var split = documents.Select(d => (d.Path, Segments: ImpliedHeadings.Split(d.Path, d.Segments, found))).ToList();

            if (found.Count > 0) {
                documents = split;
                rawToc = ImpliedHeadings.ToToc(found);
            }
        }

        var annotation = DescriptionBlocks(book.Description);
        var ownTitlePage = HasOwnTitlePage(documents[0].Segments, book.Title);

        // A book with its own title page gets the annotation right after it, unless that page already holds it.
        var annotationAfterTitlePage = ownTitlePage
                                       && annotation.Count > 0
                                       && !ContainsAnnotation(documents[0].Segments, annotation);

        var chapters = new List<Chapter>();
        var front = BuildFrontMatter(book, includeTitle: !ownTitlePage, ownTitlePage ? [] : annotation);
        var hasFront = front.Count > 0;
        if (hasFront) AddChapters(chapters, FrontMatterTitle, front);

        var documentStart = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var anchorStart = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int? annotationChapter = null;

        for (var i = 0; i < documents.Count; i++) {
            var (path, segments) = documents[i];
            documentStart[path] = chapters.Count;
            var label = Path.GetFileNameWithoutExtension(path);

            foreach (var segment in segments) {
                var first = chapters.Count;
                if (segment.Blocks.Count > 0) AddChapters(chapters, label, segment.Blocks);

                foreach (var anchor in segment.AnchorIds)
                    anchorStart[$"{path}#{anchor}"] = first;
            }

            // A book with its own title page gets the annotation right after it.
            if (i == 0 && annotationAfterTitlePage)
                annotationChapter = AddChapters(chapters, AnnotationTitle, annotation);
        }

        var toc = BuildToc(rawToc, entry => Locate(entry, documentStart, anchorStart, chapters.Count));
        if (toc.Count == 0) toc = BuildFallbackToc(chapters, documentStart);
        if (hasFront) toc.Insert(0, new TocEntry(FrontMatterTitle, 0, []));
        if (annotationChapter is { } annotationIndex)
            toc.Insert(
                toc.Count(entry => entry.ChapterIndex < annotationIndex),
                new TocEntry(AnnotationTitle, annotationIndex, []));

        return new BookContent(
            string.IsNullOrWhiteSpace(book.Title) ? Path.GetFileNameWithoutExtension(fileName) : book.Title.Trim(),
            book.Author,
            book.Language,
            chapters,
            toc,
            source,
            ResolveNotes(source, noteKeys));
    }

    // FB2 converters differ: some title pages carry the annotation, others do not. The start of its first paragraph is the probe.
    private static bool ContainsAnnotation(
        IReadOnlyList<MarkupDocumentConverter.Segment> firstDocument, IReadOnlyList<ContentBlock> annotation) {
        if (annotation[0] is not ParagraphBlock head) return false;

        var text = PlainText(head.Inlines);
        var probe = text[..Math.Min(text.Length, 60)];
        if (probe.Length == 0) return false;

        return firstDocument
            .SelectMany(segment => segment.Blocks)
            .OfType<ParagraphBlock>()
            .Any(paragraph => PlainText(paragraph.Inlines).Contains(probe, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<MarkupDocumentConverter.Segment>? ConvertDocument(
        IMarkupSource source, string path, Dictionary<string, HashSet<string>> splitIds, HashSet<string> noteKeys) {
        XDocument? document;
        try {
            document = source.ReadXml(path);
        } catch (XmlException ex) {
            throw new InvalidDataException($"Cannot parse '{path}': {ex.Message}", ex);
        }

        if (document?.Root is not { } root) return null;

        var ids = splitIds.GetValueOrDefault(path) ?? [];
        return new MarkupDocumentConverter(source, path, ids, noteKeys).Convert(root);
    }

    // A document that only shows the cover image duplicates the reader's own cover page.
    private static bool IsCoverPage(IReadOnlyList<MarkupDocumentConverter.Segment> segments, string? coverPath) {
        if (coverPath is null) return false;

        var blocks = segments.SelectMany(s => s.Blocks).Where(b => b is not EmptyLineBlock).ToList();
        return blocks.Count > 0 && blocks.All(b =>
            b is ImageBlock image && image.ResourceId.Equals(coverPath, StringComparison.OrdinalIgnoreCase));
    }

    // ── Table of contents ────────────────────────────────────────────────

    private static Dictionary<string, HashSet<string>> FragmentsByDocument(IEnumerable<RawTocEntry> entries) {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        Collect(entries);
        return result;

        void Collect(IEnumerable<RawTocEntry> level) {
            foreach (var entry in level) {
                if (entry.Path.Length > 0 && entry.Fragment is not null) {
                    if (!result.TryGetValue(entry.Path, out var ids))
                        result[entry.Path] = ids = new HashSet<string>();
                    ids.Add(entry.Fragment);
                }

                Collect(entry.Children);
            }
        }
    }

    // Anchors that were not found fall back to the start of their document.
    private static int? Locate(
        RawTocEntry entry, Dictionary<string, int> documentStart, Dictionary<string, int> anchorStart, int chapterCount) {
        var index = -1;

        if (entry.Fragment is { Length: > 0 } fragment && anchorStart.TryGetValue($"{entry.Path}#{fragment}", out var anchored))
            index = anchored;
        else if (documentStart.TryGetValue(entry.Path, out var started))
            index = started;

        return index >= 0 && index < chapterCount ? index : null;
    }

    // An entry that points nowhere is dropped and its children move up one level.
    private static List<TocEntry> BuildToc(IEnumerable<RawTocEntry> entries, Func<RawTocEntry, int?> locate) {
        var result = new List<TocEntry>();

        foreach (var entry in entries) {
            var children = BuildToc(entry.Children, locate);

            if (locate(entry) is { } index)
                result.Add(new TocEntry(string.IsNullOrWhiteSpace(entry.Title) ? UntitledSection : entry.Title, index, children));
            else
                result.AddRange(children);
        }

        return result;
    }

    // Books without a table of contents get one entry per document, named after its first heading.
    private static List<TocEntry> BuildFallbackToc(List<Chapter> chapters, Dictionary<string, int> documentStart) {
        var result = new List<TocEntry>();
        var number = 0;

        foreach (var index in documentStart.Values.Where(i => i < chapters.Count).Distinct().Order()) {
            number++;
            var heading = chapters[index].Blocks.OfType<HeadingBlock>().FirstOrDefault();
            result.Add(new TocEntry(heading is null ? $"Section {number}" : PlainText(heading.Inlines), index, []));
        }

        return result;
    }

    // ── Footnotes ────────────────────────────────────────────────────────

    private static Dictionary<string, string> ResolveNotes(IMarkupSource source, HashSet<string> noteKeys) {
        var notes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var documents = new Dictionary<string, XDocument?>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in noteKeys) {
            var separator = key.LastIndexOf('#');
            var path = key[..separator];
            var id = key[(separator + 1)..];

            if (!documents.TryGetValue(path, out var document))
                documents[path] = document = TryReadXml(source, path);

            var target = document?.Descendants().FirstOrDefault(e => e.Attribute("id")?.Value == id);
            if (target is null) continue;

            var text = ExtractNoteText(target);
            if (text.Length > 0) notes[key] = text;
        }

        return notes;
    }

    private static XDocument? TryReadXml(IMarkupSource source, string path) {
        try {
            return source.ReadXml(path);
        } catch (XmlException) {
            return null;
        }
    }

    private static string ExtractNoteText(XElement target) {
        // An inline element that wraps blocks (kindlegen puts a whole note in a span) is the note itself.
        if (MarkupVocabulary.InlineTags.Contains(Local(target)) && MarkupVocabulary.WrapsBlocks(target))
            return Limit(JoinParts(target.Elements()));

        // Any other inline anchor (e.g. <a id="n1">1</a>) is part of a larger block that holds the note.
        while (MarkupVocabulary.InlineTags.Contains(Local(target)) && target.Parent is { } parent)
            target = parent;

        var text = Collapse(target.Value).Trim();

        // fb2converter style: an empty anchor element, followed by sibling blocks that make up the note
        // (up to the next element with an id, where the next note starts).
        if (text.Length == 0)
            text = JoinParts(target.ElementsAfterSelf().TakeWhile(sibling => string.IsNullOrEmpty(sibling.Attribute("id")?.Value)));

        return Limit(text);
    }

    // The text of the blocks of a note, without the note number (a "title…" class).
    private static string JoinParts(IEnumerable<XElement> blocks) =>
        string.Join(' ', blocks
            .Where(block => !MarkupVocabulary.Classes(block).Any(c => c.StartsWith("title", StringComparison.OrdinalIgnoreCase)))
            .Select(block => Collapse(block.Value).Trim())
            .Where(part => part.Length > 0));

    private static string Limit(string text) => text.Length > MaxNoteLength ? text[..MaxNoteLength] + "…" : text;

    // ── Helpers ────────────────────────────────────────────────────────

    private static List<ContentBlock> BuildFrontMatter(
        MarkupBook book, bool includeTitle, IReadOnlyList<ContentBlock> annotation) {
        var blocks = new List<ContentBlock>();

        if (book.CoverImagePath is { } cover)
            blocks.Add(new ImageBlock(cover));

        if (includeTitle) {
            if (!string.IsNullOrWhiteSpace(book.Title))
                blocks.Add(new HeadingBlock(1, [new TextRun(book.Title.Trim())]));
            if (!string.IsNullOrWhiteSpace(book.Author))
                blocks.Add(new SubtitleBlock([new TextRun(book.Author)]));
        }

        if (annotation.Count > 0) {
            blocks.Add(EmptyLineBlock.Instance);
            blocks.AddRange(annotation);
        }

        return blocks;
    }

    // Books converted from FB2 usually carry their own title page; adding another one would duplicate it.
    private static bool HasOwnTitlePage(IReadOnlyList<MarkupDocumentConverter.Segment> firstDocument, string? title) {
        if (string.IsNullOrWhiteSpace(title)) return false;

        var first = firstDocument.SelectMany(s => s.Blocks).FirstOrDefault();
        return first is HeadingBlock heading
               && PlainText(heading.Inlines).Contains(title.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    // Descriptions are plain text or escaped HTML: paragraph-like markup becomes a blank line, other tags are dropped.
    private static List<ContentBlock> DescriptionBlocks(string? description) {
        if (string.IsNullOrWhiteSpace(description)) return [];

        var text = WebUtility.HtmlDecode(description);
        text = ParagraphMarkup.Replace(text, "\n\n");
        text = AnyTag.Replace(text, string.Empty);

        return BlankLine.Split(text)
            .Select(paragraph => Collapse(paragraph).Trim())
            .Where(paragraph => paragraph.Length > 0)
            .Select(paragraph => (ContentBlock)new ParagraphBlock([new TextRun(paragraph)]))
            .ToList();
    }
}
