// Folio.Formats.Fb2/Epub/XhtmlRenderer.cs

using System.Xml.Linq;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Fb2.Epub.EpubXml;

namespace Folio.Formats.Fb2.Epub;

/// <summary>
/// Renders the format-independent content blocks as XHTML. Images and notes are registered
/// in the catalogs on the way, so the package writer learns what it has to carry.
/// </summary>
internal sealed class XhtmlRenderer(ImageCatalog images, NoteCatalog notes) {
    private static readonly (InlineStyle Style, string Tag)[] StyleTags = [
        (InlineStyle.Strong, "strong"),
        (InlineStyle.Emphasis, "em"),
        (InlineStyle.Strikethrough, "del"),
        (InlineStyle.Subscript, "sub"),
        (InlineStyle.Superscript, "sup"),
        (InlineStyle.Code, "code")
    ];

    public IEnumerable<XElement> RenderBlocks(IEnumerable<ContentBlock> blocks) =>
        blocks.SelectMany(block => RenderBlock(block));

    // ── Blocks ───────────────────────────────────────────────────────────

    private IEnumerable<XElement> RenderBlock(ContentBlock block) {
        switch (block) {
            case ParagraphBlock paragraph:
                yield return Block("p", null, RenderInlines(paragraph.Inlines));
                break;
            case HeadingBlock heading:
                yield return Block($"h{Math.Clamp(heading.Level, 1, 6)}", null, RenderInlines(heading.Inlines));
                break;
            case SubtitleBlock subtitle:
                yield return Block("p", "subtitle", RenderInlines(subtitle.Inlines));
                break;
            case TextAuthorBlock author:
                yield return Block("p", "text-author", RenderInlines(author.Inlines));
                break;
            case StanzaBlock stanza:
                yield return Block("div", "stanza", stanza.Lines.Select(line => Block("p", "v", RenderInlines(line))).ToList());
                break;
            case ImageBlock image:
                if (images.Register(image.ResourceId) is { } path)
                    yield return Block("div", "image", Img(path));
                break;
            case EmptyLineBlock:
                yield return Block("p", "empty-line", "\u00A0");
                break;
            case QuoteBlock quote:
                yield return RenderQuote(quote);
                break;
        }
    }

    private XElement RenderQuote(QuoteBlock quote) {
        var (tag, cssClass) = quote.Kind switch {
            QuoteKind.Poem => ("div", "poem"),
            QuoteKind.Epigraph => ("blockquote", "epigraph"),
            _ => ("blockquote", "cite")
        };

        return Block(tag, cssClass, RenderBlocks(quote.Blocks).ToList());
    }

    // ── Inlines ──────────────────────────────────────────────────────────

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
                yield return RenderLink(link);
                break;
            case InlineImage image:
                if (images.Register(image.ResourceId) is { } path)
                    yield return Img(path, "inline");
                break;
            case LineBreakInline:
                yield return new XElement(Xhtml + "br");
                break;
        }
    }

    // Combined styles (e.g. bold italic) become nested elements.
    private IEnumerable<XNode> RenderStyled(StyledSpan span) {
        IEnumerable<XNode> nodes = RenderInlines(span.Children);

        foreach (var (style, tag) in StyleTags) {
            if (span.Style.HasFlag(style)) nodes = [Html(tag, nodes)];
        }

        return nodes;
    }

    // A reference to an unknown note (FB2 links to sections use the same syntax) keeps its label as plain text.
    private IEnumerable<XNode> RenderNoteReference(NoteReference note) {
        var label = RenderInlines(note.Label);
        if (notes.Reference(note.NoteId) is not { } id) return label;

        var link = Block("a", "noteref", label);
        link.SetAttributeValue("href", $"{NotesPath}#{id}");
        link.SetAttributeValue(Ops + "type", "noteref");

        return [link];
    }

    private XElement RenderLink(LinkSpan link) {
        var anchor = Html("a", RenderInlines(link.Children));
        anchor.SetAttributeValue("href", Clean(link.Href));

        return anchor;
    }

    // ── Elements ─────────────────────────────────────────────────────────

    private static XElement Block(string name, string? cssClass, object content) {
        var element = Html(name, content);
        if (cssClass is not null) element.SetAttributeValue("class", cssClass);

        return element;
    }
}
