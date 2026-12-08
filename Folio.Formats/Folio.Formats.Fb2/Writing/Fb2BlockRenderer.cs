// Folio.Formats.Fb2/Writing/Fb2BlockRenderer.cs

using System.Xml.Linq;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Fb2.Epub;
using static Folio.Formats.Fb2.Epub.EpubXml;
using static Folio.Formats.Fb2.Writing.Fb2Xml;

namespace Folio.Formats.Fb2.Writing;

/// <summary>
/// Renders the format-independent content blocks as FB2 elements. Images and notes are registered
/// in the catalogs on the way, so the document writer learns what it has to carry.
/// </summary>
/// <remarks>FB2 is stricter than XHTML about what may stand where; the rules are applied here, in one place.</remarks>
internal sealed class Fb2BlockRenderer(ImageCatalog images, NoteCatalog notes) {
    private static readonly (InlineStyle Style, string Tag)[] StyleTags = [
        (InlineStyle.Strong, "strong"),
        (InlineStyle.Emphasis, "emphasis"),
        (InlineStyle.Strikethrough, "strikethrough"),
        (InlineStyle.Subscript, "sub"),
        (InlineStyle.Superscript, "sup"),
        (InlineStyle.Code, "code")
    ];

    // ── Sections ─────────────────────────────────────────────────────────

    /// <summary>Renders a section with its subsections.</summary>
    public XElement RenderSection(SectionNode node) {
        // The heading that opens the text is the real title: it keeps its formatting and line breaks.
        // The table of contents entry is the fallback, because chapter titles of converted books are often file names.
        var heading = node.Blocks.FirstOrDefault() as HeadingBlock;
        IReadOnlyList<ContentBlock> blocks = heading is null ? node.Blocks : [.. node.Blocks.Skip(1)];
        var title = (heading is null ? null : RenderTitle(heading.Inlines)) ?? TitleFromText(node.Title);

        var content = RenderBlocks(blocks).ToList();
        var children = node.Children.Select(child => RenderSection(child)).ToList();

        // The schema requires a section to hold at least one block.
        if (children.Count == 0 && content.Count == 0) content.Add(El("empty-line"));

        // A section holds either subsections or text, so the text of a section that has both opens an untitled subsection.
        if (children.Count > 0 && content.Count > 0) content = [El("section", content)];

        return El("section", title, content, children);
    }

    private XElement? RenderTitle(IReadOnlyList<ContentInline> inlines) {
        var lines = Lines("p", inlines).ToList();
        return lines.Count > 0 ? El("title", lines) : null;
    }

    private static XElement? TitleFromText(string text) =>
        string.IsNullOrWhiteSpace(text) ? null : El("title", El("p", Clean(text.Trim())));

    // ── Blocks ───────────────────────────────────────────────────────────

    private IEnumerable<XElement> RenderBlocks(IReadOnlyList<ContentBlock> blocks) {
        // An epigraph is only valid right after the title; anywhere else a quote degrades to a cite.
        var epigraphs = blocks
            .TakeWhile(block => block is QuoteBlock { Kind: QuoteKind.Epigraph })
            .Cast<QuoteBlock>()
            .ToList();

        foreach (var epigraph in epigraphs) {
            var content = RenderCiteContent(epigraph.Blocks);
            if (content.Count > 0) yield return El("epigraph", content);
        }

        foreach (var element in blocks.Skip(epigraphs.Count).SelectMany(block => RenderBlock(block)))
            yield return element;
    }

    private IEnumerable<XElement> RenderBlock(ContentBlock block) {
        switch (block) {
            case ParagraphBlock paragraph:
                foreach (var line in Lines("p", paragraph.Inlines)) yield return line;
                break;
            case HeadingBlock heading:
                // FB2 has titles only for sections, so every further heading is a subtitle.
                foreach (var line in Lines("subtitle", heading.Inlines)) yield return line;
                break;
            case SubtitleBlock subtitle:
                foreach (var line in Lines("subtitle", subtitle.Inlines)) yield return line;
                break;
            case TextAuthorBlock author:
                // A <text-author> is valid only inside poems and quotes; in the text it is an ordinary paragraph.
                foreach (var line in Lines("p", author.Inlines)) yield return line;
                break;
            case StanzaBlock stanza:
                yield return El("poem", RenderStanza(stanza));
                break;
            case ImageBlock image:
                foreach (var element in RenderImage(image.ResourceId)) yield return element;
                break;
            case EmptyLineBlock:
                yield return El("empty-line");
                break;
            case QuoteBlock quote:
                foreach (var element in RenderQuote(quote)) yield return element;
                break;
        }
    }

    private IEnumerable<XElement> RenderImage(string resourceId) {
        if (images.Register(resourceId) is { } path)
            yield return Image(path);
    }

    // ── Quotes and poems ─────────────────────────────────────────────────

    private IEnumerable<XElement> RenderQuote(QuoteBlock quote) {
        if (quote.Kind == QuoteKind.Poem && RenderPoem(quote.Blocks) is { } poem) {
            yield return poem;
            yield break;
        }

        var content = RenderCiteContent(quote.Blocks);
        if (content.Count > 0) yield return El("cite", content);
    }

    // A poem consists of stanzas only (and a title and authors). Anything else would be lost, so the caller falls back to a cite.
    private XElement? RenderPoem(IReadOnlyList<ContentBlock> blocks) {
        var body = blocks
            .SkipWhile(block => block is SubtitleBlock)
            .Where(block => block is not (EmptyLineBlock or TextAuthorBlock))
            .ToList();

        if (body.Count == 0 || body.Any(block => block is not StanzaBlock)) return null;

        var titles = blocks
            .TakeWhile(block => block is SubtitleBlock)
            .Cast<SubtitleBlock>()
            .SelectMany(subtitle => Lines("p", subtitle.Inlines))
            .ToList();

        var authors = blocks.OfType<TextAuthorBlock>().SelectMany(author => Lines("text-author", author.Inlines));

        return El("poem",
            titles.Count > 0 ? El("title", titles) : null,
            body.Cast<StanzaBlock>().Select(stanza => RenderStanza(stanza)),
            authors);
    }

    private XElement RenderStanza(StanzaBlock stanza) =>
        El("stanza", stanza.Lines.Select(line => El("v", RenderInlines(line))));

    // The content of a cite or an epigraph; the schema wants the authors after the text.
    private List<XElement> RenderCiteContent(IReadOnlyList<ContentBlock> blocks) {
        var elements = blocks.SelectMany(block => RenderQuoted(block)).ToList();

        return [
            .. elements.Where(element => element.Name.LocalName != "text-author"),
            .. elements.Where(element => element.Name.LocalName == "text-author")
        ];
    }

    private IEnumerable<XElement> RenderQuoted(ContentBlock block) {
        switch (block) {
            case TextAuthorBlock author:
                foreach (var line in Lines("text-author", author.Inlines)) yield return line;
                break;
            case QuoteBlock { Kind: QuoteKind.Poem } quote when RenderPoem(quote.Blocks) is { } poem:
                yield return poem;
                break;
            case QuoteBlock nested:
                // Quotes do not nest in FB2 (except poems), so a nested one is flattened into its parent.
                foreach (var element in nested.Blocks.SelectMany(inner => RenderQuoted(inner))) yield return element;
                break;
            case ImageBlock:
                // Images are not allowed inside quotes.
                break;
            default:
                foreach (var element in RenderBlock(block)) yield return element;
                break;
        }
    }

    // ── Inlines ──────────────────────────────────────────────────────────

    // A line break has no FB2 element: it splits the block into several elements of the same kind.
    private IEnumerable<XElement> Lines(string tag, IEnumerable<ContentInline> inlines) =>
        SplitAtBreaks(inlines).Select(line => El(tag, RenderInlines(line)));

    private static IEnumerable<List<ContentInline>> SplitAtBreaks(IEnumerable<ContentInline> inlines) {
        var line = new List<ContentInline>();

        foreach (var inline in inlines) {
            if (inline is not LineBreakInline) {
                line.Add(inline);
                continue;
            }

            if (line.Count > 0) yield return line;
            line = [];
        }

        if (line.Count > 0) yield return line;
    }

    private List<XNode> RenderInlines(IEnumerable<ContentInline> inlines) =>
        [.. inlines.SelectMany(inline => RenderInline(inline))];

    private IEnumerable<XNode> RenderInline(ContentInline inline) {
        switch (inline) {
            case TextRun text:
                yield return new XText(Clean(text.Text));
                break;
            case StyledSpan span:
                foreach (var node in RenderStyled(span)) yield return node;
                break;
            case NoteReference note:
                foreach (var node in RenderNoteReference(note)) yield return node;
                break;
            case LinkSpan link:
                foreach (var node in RenderLink(link)) yield return node;
                break;
            case InlineImage image:
                foreach (var element in RenderImage(image.ResourceId)) yield return element;
                break;
            case LineBreakInline:
                // Only a break nested in a span gets here (the others split the block), and it reads as a space.
                yield return new XText(" ");
                break;
        }
    }

    // Combined styles (e.g. bold italic) become nested elements.
    private IEnumerable<XNode> RenderStyled(StyledSpan span) {
        IEnumerable<XNode> nodes = RenderInlines(span.Children);

        foreach (var (style, tag) in StyleTags) {
            if (span.Style.HasFlag(style)) nodes = [El(tag, nodes)];
        }

        return nodes;
    }

    // A reference to an unknown note keeps its label as plain text.
    private IEnumerable<XNode> RenderNoteReference(NoteReference note) {
        var label = RenderInlines(note.Label);
        if (notes.Reference(note.NoteId) is not { } id) return label;

        return [El("a", new XAttribute(XLink + "href", "#" + id), new XAttribute("type", "note"), label)];
    }

    // Only absolute web and mail links survive: the internal paths of an EPUB mean nothing in FB2.
    private IEnumerable<XNode> RenderLink(LinkSpan link) {
        var children = RenderInlines(link.Children);
        if (!IsExternal(link.Href)) return children;

        return [El("a", new XAttribute(XLink + "href", Clean(link.Href)), children)];
    }

    private static bool IsExternal(string href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto";
}
