// Folio.Formats.Abstractions/Content/ContentBlocks.cs

namespace Folio.Formats.Abstractions.Content;

// ── Inline content ───────────────────────────────────────────────────────

[Flags]
public enum InlineStyle {
    None = 0,
    Emphasis = 1,
    Strong = 2,
    Strikethrough = 4,
    Subscript = 8,
    Superscript = 16,
    Code = 32
}

public abstract record ContentInline;

public sealed record TextRun(string Text) : ContentInline;

public sealed record StyledSpan(InlineStyle Style, IReadOnlyList<ContentInline> Children) : ContentInline;

/// <summary>Reference to a footnote; the note text is looked up in <see cref="BookContent.Notes"/>.</summary>
public sealed record NoteReference(string NoteId, IReadOnlyList<ContentInline> Label) : ContentInline;

public sealed record LinkSpan(string Href, IReadOnlyList<ContentInline> Children) : ContentInline;

public sealed record InlineImage(string ResourceId) : ContentInline;

// ── Block content ────────────────────────────────────────────────────────

public enum QuoteKind { Epigraph, Cite, Poem }

public abstract record ContentBlock;

public sealed record ParagraphBlock(IReadOnlyList<ContentInline> Inlines) : ContentBlock;

public sealed record HeadingBlock(int Level, IReadOnlyList<ContentInline> Inlines) : ContentBlock;

public sealed record SubtitleBlock(IReadOnlyList<ContentInline> Inlines) : ContentBlock;

public sealed record TextAuthorBlock(IReadOnlyList<ContentInline> Inlines) : ContentBlock;

/// <summary>A stanza of a poem: one inline sequence per verse line.</summary>
public sealed record StanzaBlock(IReadOnlyList<IReadOnlyList<ContentInline>> Lines) : ContentBlock;

public sealed record ImageBlock(string ResourceId) : ContentBlock;

public sealed record EmptyLineBlock : ContentBlock {
    public static EmptyLineBlock Instance { get; } = new();
}

/// <summary>Epigraph, citation or poem: a group of blocks rendered as an indented section.</summary>
public sealed record QuoteBlock(QuoteKind Kind, IReadOnlyList<ContentBlock> Blocks) : ContentBlock;

/// <summary>A forced line break inside a block (e.g. between the lines of a multi-line title).</summary>
public sealed record LineBreakInline : ContentInline {
    public static LineBreakInline Instance { get; } = new();
}
