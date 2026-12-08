// Folio.Formats/Shared/Markup/MarkupDocumentConverter.cs

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Shared.TextNormalizer;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Shared.Markup;

/// <summary>
/// Converts one XHTML document of a book into content blocks. Book CSS is ignored on purpose:
/// structure comes from tags and well-known class names, appearance from the reader's own typography.
/// </summary>
internal sealed partial class MarkupDocumentConverter {
    /// <summary>A run of blocks that starts at one or more TOC anchors (the first segment may have none).</summary>
    public sealed class Segment {
        public List<string> AnchorIds { get; } = [];
        public List<ContentBlock> Blocks { get; } = [];
    }

    private static readonly HashSet<string> SkippedTags = ["head", "script", "style", "noscript", "title"];

    private static readonly HashSet<string> NoteClasses = new(StringComparer.OrdinalIgnoreCase) {
        "anchor", "noteref", "footnote", "footnote-ref", "note", "notelink"
    };

    private readonly IMarkupSource _source;
    private readonly string _documentPath;
    private readonly IReadOnlySet<string> _splitIds;
    private readonly ISet<string> _noteKeys;
    private readonly List<Segment> _segments = [];

    private Segment _current;
    private List<ContentBlock> _blocks;
    private int _nesting;

    /// <param name="splitIds">Anchors in this document that the table of contents points at.</param>
    /// <param name="noteKeys">Collects the targets of discovered footnote links (archive path + '#' + id).</param>
    public MarkupDocumentConverter(IMarkupSource source, string documentPath, IReadOnlySet<string> splitIds, ISet<string> noteKeys) {
        _source = source;
        _documentPath = documentPath;
        _splitIds = splitIds;
        _noteKeys = noteKeys;

        _current = new Segment();
        _segments.Add(_current);
        _blocks = _current.Blocks;
    }

    public IReadOnlyList<Segment> Convert(XElement root) {
        Walk(Children(root, "body").FirstOrDefault() ?? root);
        return _segments;
    }

    // ── Segments ─────────────────────────────────────────────────────────

    private void StartSegment(string anchorId) {
        // An anchor met before any content just labels the current, still empty, segment.
        if (_current.Blocks.Count == 0) {
            _current.AnchorIds.Add(anchorId);
            return;
        }

        _current = new Segment();
        _current.AnchorIds.Add(anchorId);
        _segments.Add(_current);
        _blocks = _current.Blocks;
    }

    // ── Block level ──────────────────────────────────────────────────────

    // Flattens containers; loose text and inline elements between blocks form implicit paragraphs.
    private void Walk(XElement container) {
        var loose = new List<ContentInline>();

        foreach (var node in container.Nodes()) {
            switch (node) {
                case XText text:
                    AppendText(loose, text.Value);
                    break;

                case XElement element:
                    if (_nesting == 0 && element.Attribute("id")?.Value is { } id && _splitIds.Contains(id)) {
                        FlushLoose(loose);
                        StartSegment(id);
                    }

                    if (!MarkupVocabulary.InlineTags.Contains(Local(element))) {
                        FlushLoose(loose);
                        ConvertBlockElement(element);
                    } else if (MarkupVocabulary.WrapsBlocks(element)) {
                        // An inline element that wraps blocks is transparent: its children are blocks of the container.
                        FlushLoose(loose);
                        Walk(element);
                    } else {
                        AppendInline(loose, element);
                    }
                    break;
            }
        }

        FlushLoose(loose);
    }

    private void FlushLoose(List<ContentInline> loose) {
        TrimEdges(loose);

        if (loose.Count == 1 && loose[0] is InlineImage image)
            _blocks.Add(new ImageBlock(image.ResourceId));
        else if (loose.Count > 0)
            _blocks.Add(new ParagraphBlock(loose.ToList()));

        loose.Clear();
    }

    private void ConvertBlockElement(XElement element) {
        var tag = Local(element);
        var classes = MarkupVocabulary.Classes(element);

        if (SkippedTags.Contains(tag) || IsDecorative(classes)) return;

        switch (tag) {
            case "p":
                AddParagraph(element, classes);
                break;
            case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                AddHeading(tag[1] - '0', ReadLines(element));
                break;
            case "hr":
                _blocks.Add(EmptyLineBlock.Instance);
                break;
            case "svg":
                AddSvgImage(element);
                break;
            case "ul" or "ol":
                AddList(element, ordered: tag == "ol");
                break;
            case "blockquote":
                _blocks.Add(new QuoteBlock(QuoteKind.Cite, Collect(element)));
                break;
            case "table":
                AddTable(element);
                break;
            case "pre":
                AddPreformatted(element);
                break;
            default:
                ConvertContainer(element, classes);
                break;
        }
    }

    // Generic containers (div, section, ...): well-known class names give them meaning, otherwise they are flattened.
    private void ConvertContainer(XElement element, HashSet<string> classes) {
        if (HeadingLevel(classes) is { } level) {
            AddHeading(level, ReadLines(element));
        } else if (classes.Contains("emptyline")) {
            _blocks.Add(EmptyLineBlock.Instance);
        } else if (classes.Contains("stanza")) {
            AddStanza(element);
        } else if (classes.Contains("poem")) {
            _blocks.Add(new QuoteBlock(QuoteKind.Poem, Collect(element)));
        } else if (classes.Contains("epigraph")) {
            _blocks.Add(new QuoteBlock(QuoteKind.Epigraph, Collect(element)));
        } else if (classes.Contains("cite")) {
            _blocks.Add(new QuoteBlock(QuoteKind.Cite, Collect(element)));
        } else if (classes.Contains("titlenotes")) {
            AddSubtitle(ReadLines(element));
        } else {
            Walk(element);
        }
    }

    private void AddParagraph(XElement element, HashSet<string> classes) {
        var inlines = ReadBlockInlines(element);

        // An empty paragraph is deliberate spacing.
        if (inlines.Count == 0) {
            _blocks.Add(EmptyLineBlock.Instance);
        } else if (inlines is [InlineImage image]) {
            _blocks.Add(new ImageBlock(image.ResourceId));
        } else {
            _blocks.Add(ClassifyParagraph(inlines, classes));
        }
    }

    private static ContentBlock ClassifyParagraph(List<ContentInline> inlines, HashSet<string> classes) {
        if (classes.Contains("subtitle") || classes.Contains("title")) return new SubtitleBlock(inlines);
        if (classes.Contains("text-author") || classes.Contains("author")) return new TextAuthorBlock(inlines);
        if (classes.Contains("epigraph")) return new QuoteBlock(QuoteKind.Epigraph, [new ParagraphBlock(inlines)]);

        return new ParagraphBlock(inlines);
    }

    private void AddHeading(int level, List<ContentInline> inlines) {
        if (inlines.Count > 0) _blocks.Add(new HeadingBlock(level, inlines));
    }

    private void AddSubtitle(List<ContentInline> inlines) {
        if (inlines.Count > 0) _blocks.Add(new SubtitleBlock(inlines));
    }

    private void AddStanza(XElement element) {
        var lines = Children(element, "p")
            .Select(line => ReadBlockInlines(line))
            .Where(line => line.Count > 0)
            .Select(line => (IReadOnlyList<ContentInline>)line)
            .ToList();

        if (lines.Count > 0) _blocks.Add(new StanzaBlock(lines));
    }

    private void AddPreformatted(XElement element) {
        var lines = element.Value.Split('\n')
            .Select(line => (IReadOnlyList<ContentInline>)[new TextRun(line.TrimEnd('\r'))])
            .ToList();

        _blocks.Add(new StanzaBlock(lines));
    }

    private void AddList(XElement list, bool ordered) {
        var number = 0;
        foreach (var item in Children(list, "li")) {
            number++;

            var inlines = new List<ContentInline> { new TextRun(ordered ? $"{number}. " : "• ") };
            inlines.AddRange(ReadInlines(item));
            TrimEdges(inlines);

            _blocks.Add(new ParagraphBlock(inlines));
        }
    }

    // Tables are flattened: one paragraph per row, cells separated by a bar.
    private void AddTable(XElement table) {
        foreach (var row in table.Descendants().Where(e => Local(e) == "tr")) {
            var cells = row.Elements().Select(cell => Collapse(cell.Value).Trim()).Where(text => text.Length > 0);
            var line = string.Join(" | ", cells);
            if (line.Length > 0) _blocks.Add(new ParagraphBlock([new TextRun(line)]));
        }
    }

    // Cover pages are often an <svg> wrapping an <image>.
    private void AddSvgImage(XElement svg) {
        var image = svg.Descendants().FirstOrDefault(e => Local(e) == "image");
        if (ResolveResource(image is null ? null : AttributeValue(image, "href")) is { } resource)
            _blocks.Add(new ImageBlock(resource));
    }

    // Converts a nested container into its own block list; TOC anchors inside it are not split points.
    private List<ContentBlock> Collect(XElement element) {
        var outer = _blocks;
        var nested = new List<ContentBlock>();

        _blocks = nested;
        _nesting++;
        try {
            Walk(element);
        } finally {
            _nesting--;
            _blocks = outer;
        }

        return nested;
    }

    // Titles, epigraphs and notes are often several paragraphs: they become lines of one block.
    private List<ContentInline> ReadLines(XElement element) {
        var lines = Children(element, "p")
            .Select(line => ReadBlockInlines(line))
            .Where(line => line.Count > 0)
            .ToList();

        if (lines.Count == 0) return ReadBlockInlines(element);

        var result = new List<ContentInline>();
        foreach (var line in lines) {
            if (result.Count > 0) result.Add(LineBreakInline.Instance);
            result.AddRange(line);
        }

        return result;
    }

    // ── Inline level ─────────────────────────────────────────────────────

    private List<ContentInline> ReadBlockInlines(XElement element) {
        var inlines = ReadInlines(element);
        TrimEdges(inlines);
        return inlines;
    }

    // Edge whitespace is NOT trimmed here: inside nested spans it is significant ("very <b>good</b>").
    private List<ContentInline> ReadInlines(XElement parent) {
        var result = new List<ContentInline>();

        foreach (var node in parent.Nodes()) {
            switch (node) {
                case XText text:
                    AppendText(result, text.Value);
                    break;
                case XElement element:
                    AppendInline(result, element);
                    break;
            }
        }

        return result;
    }

    private static void AppendText(List<ContentInline> target, string text) {
        var value = Collapse(text);
        if (value.Length > 0) target.Add(new TextRun(value));
    }

    private void AppendInline(List<ContentInline> target, XElement element) {
        var tag = Local(element);
        var classes = MarkupVocabulary.Classes(element);
        if (IsDecorative(classes)) return;

        switch (tag) {
            case "br":
                target.Add(LineBreakInline.Instance);
                return;
            case "img":
                if (ResolveResource(element.Attribute("src")?.Value) is { } image)
                    target.Add(new InlineImage(image));
                return;
            case "a":
                AppendLink(target, element, classes);
                return;
        }

        var children = ReadInlines(element);
        var style = StyleOf(tag, classes);

        if (style == InlineStyle.None) target.AddRange(children);
        else target.Add(new StyledSpan(style, children));
    }

    private void AppendLink(List<ContentInline> target, XElement link, HashSet<string> classes) {
        var children = ReadInlines(link);
        var href = link.Attribute("href")?.Value;

        // An anchor without a target (e.g. a page marker) only carries its content.
        if (string.IsNullOrWhiteSpace(href)) {
            target.AddRange(children);
        } else if (Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") {
            target.Add(new LinkSpan(href, children));
        } else if (IsNoteLink(link, classes, PlainText(children)) && ResolveNoteKey(href) is { } key) {
            _noteKeys.Add(key);
            target.Add(new NoteReference(key, children));
        } else {
            // Other internal links are not navigable yet.
            target.AddRange(children);
        }
    }

    private static bool IsNoteLink(XElement link, HashSet<string> classes, string label) =>
        classes.Overlaps(NoteClasses)
        || link.Attributes().Any(a => a.Name.LocalName is "type" or "role"
                                      && (a.Value.Contains("noteref") || a.Value.Contains("footnote")))
        || NoteMarkerRegex().IsMatch(label);

    private string? ResolveNoteKey(string href) {
        var (path, fragment) = ArchivePaths.ResolveHref(_documentPath, href);
        return fragment is not null && _source.Exists(path) ? $"{path}#{fragment}" : null;
    }

    private string? ResolveResource(string? reference) {
        if (string.IsNullOrWhiteSpace(reference)) return null;

        var path = ArchivePaths.Resolve(_documentPath, reference);
        return _source.Exists(path) ? path : null;
    }

    private static InlineStyle StyleOf(string tag, HashSet<string> classes) {
        var style = tag switch {
            "em" or "i" or "cite" or "dfn" or "var" => InlineStyle.Emphasis,
            "strong" or "b" => InlineStyle.Strong,
            "s" or "strike" or "del" => InlineStyle.Strikethrough,
            "sup" => InlineStyle.Superscript,
            "sub" => InlineStyle.Subscript,
            "code" or "tt" or "kbd" or "samp" => InlineStyle.Code,
            _ => InlineStyle.None
        };

        if (classes.Contains("emphasis") || classes.Contains("italic")) style |= InlineStyle.Emphasis;
        if (classes.Contains("strong") || classes.Contains("bold")) style |= InlineStyle.Strong;
        if (classes.Contains("strike")) style |= InlineStyle.Strikethrough;
        if (classes.Contains("sup")) style |= InlineStyle.Superscript;
        if (classes.Contains("sub")) style |= InlineStyle.Subscript;

        return style;
    }

    // ── Classes ──────────────────────────────────────────────────────────

    // Ornaments (vignettes) and hidden anchors add nothing to the text.
    private static bool IsDecorative(HashSet<string> classes) =>
        classes.Contains("inlineanchor") || classes.Any(c => c.Contains("vignette", StringComparison.OrdinalIgnoreCase));

    // fb2converter marks headings with div.h0 .. div.h6 instead of heading tags.
    private static int? HeadingLevel(HashSet<string> classes) {
        var match = classes.FirstOrDefault(c => HeadingClassRegex().IsMatch(c));
        return match is null ? null : Math.Max(1, match[1] - '0');
    }

    [GeneratedRegex(@"^h[0-6]$", RegexOptions.IgnoreCase)]
    private static partial Regex HeadingClassRegex();

    // A short numeric or symbolic marker: [1], (2), 3, *, †
    [GeneratedRegex(@"^[\[(]?(\d{1,4}|[*†‡§]+)[\])]?$")]
    private static partial Regex NoteMarkerRegex();
}
