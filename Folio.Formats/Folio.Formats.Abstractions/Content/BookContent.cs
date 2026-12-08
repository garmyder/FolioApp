// Folio.Formats.Abstractions/Content/BookContent.cs

namespace Folio.Formats.Abstractions.Content;

/// <summary>Provides binary resources (images) referenced by content blocks.</summary>
public interface IBookResources {
    /// <summary>Returns the resource bytes, or null when the id is unknown.</summary>
    byte[]? GetResource(string id);
}

public sealed class DictionaryBookResources(IReadOnlyDictionary<string, byte[]> items) : IBookResources {
    public byte[]? GetResource(string id) => items.GetValueOrDefault(id);
}

/// <summary>Table-of-contents node pointing at the first chapter of a section.</summary>
public sealed record TocEntry(string Title, int ChapterIndex, IReadOnlyList<TocEntry> Children);

/// <summary>One independently rendered unit of the book (rendered as a single FlowDocument).</summary>
public sealed record Chapter(string Title, IReadOnlyList<ContentBlock> Blocks) {
    /// <summary>Approximate amount of text; weights reading progress. Never zero.</summary>
    public int TextLength { get; } = Math.Max(1, ContentMetrics.CountBlocks(Blocks));
}

/// <summary>Format-independent representation of a parsed book.</summary>
public sealed record BookContent(
    string Title,
    string? Author,
    string? Language,
    IReadOnlyList<Chapter> Chapters,
    IReadOnlyList<TocEntry> Toc,
    IBookResources Resources,
    IReadOnlyDictionary<string, string> Notes) {
    public int TotalTextLength { get; } = Chapters.Sum(c => c.TextLength);
}

/// <summary>Text-length metrics of the content model; public so that parsers can slice chapters by size.</summary>
public static class ContentMetrics {
    public static int CountBlocks(IEnumerable<ContentBlock> blocks) => blocks.Sum(b => CountBlock(b));

    private static int CountBlock(ContentBlock block) => block switch {
        ParagraphBlock p => CountInlines(p.Inlines),
        HeadingBlock h => CountInlines(h.Inlines),
        SubtitleBlock s => CountInlines(s.Inlines),
        TextAuthorBlock a => CountInlines(a.Inlines),
        StanzaBlock st => st.Lines.Sum(line => CountInlines(line)),
        QuoteBlock q => CountBlocks(q.Blocks),
        _ => 0
    };

    private static int CountInlines(IEnumerable<ContentInline> inlines) => inlines.Sum(i => CountInline(i));

    private static int CountInline(ContentInline inline) => inline switch {
        TextRun t => t.Text.Length,
        StyledSpan s => CountInlines(s.Children),
        LinkSpan l => CountInlines(l.Children),
        _ => 0
    };
}