// Folio.Formats.Fb2/Writing/SectionTreeBuilder.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Fb2.Writing;

/// <summary>A section of the FB2 body: the text that belongs to a table of contents entry, and its subsections.</summary>
internal sealed record SectionNode(string Title, IReadOnlyList<ContentBlock> Blocks, IReadOnlyList<SectionNode> Children);

/// <summary>
/// Turns the flat chapters of a book and its nested table of contents into the nested sections that FB2 needs.
/// Chapters are only an internal split of the text, so the table of contents alone decides the structure.
/// </summary>
internal static class SectionTreeBuilder {
    /// <summary>
    /// Builds the top-level sections. Text before the first entry (or the whole text of a book without a table
    /// of contents) becomes an untitled section at the start.
    /// </summary>
    public static IReadOnlyList<SectionNode> Build(BookContent content) {
        var root = Create(new TocEntry(string.Empty, 0, content.Toc), content.Chapters, 0, content.Chapters.Count);

        return root.Blocks.Count > 0
            ? [new SectionNode(string.Empty, root.Blocks, []), .. root.Children]
            : root.Children;
    }

    // The entry owns the chapters [start, end): its own text runs up to the first subsection, the rest belongs to the subsections.
    private static SectionNode Create(TocEntry entry, IReadOnlyList<Chapter> chapters, int start, int end) {
        var starts = ClampStarts(entry.Children, start, end);
        var ownEnd = starts.Count > 0 ? starts[0] : end;

        var children = entry.Children
            .Select((child, index) => Create(child, chapters, starts[index], index + 1 < starts.Count ? starts[index + 1] : end))
            .ToList();

        var blocks = chapters.Skip(start).Take(ownEnd - start).SelectMany(chapter => chapter.Blocks).ToList();
        return new SectionNode(entry.Title, blocks, children);
    }

    // Starts never go backwards or outside the range, so a malformed table of contents cannot duplicate or lose a chapter.
    private static List<int> ClampStarts(IReadOnlyList<TocEntry> entries, int start, int end) {
        var starts = new List<int>(entries.Count);
        var floor = start;

        foreach (var entry in entries)
            starts.Add(floor = Math.Clamp(entry.ChapterIndex, floor, end));

        return starts;
    }
}
