// Folio.Formats.Fb2/Writing/GeneratedFrontMatter.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Fb2.Writing;

/// <summary>
/// Recognizes the title page that the content readers generate for books without one of their own:
/// cover, title, author and annotation. FB2 carries all of them in title-info, so keeping the page would repeat them.
/// </summary>
internal static class GeneratedFrontMatter {
    // The first words of the annotation are enough to tell it from other text, whatever markup its source had.
    private const int AnnotationProbeLength = 40;

    /// <summary>
    /// True when the section is the generated title page: only the title, the author and the annotation of the book,
    /// or nothing at all once the cover was taken out (the reader's page of a book with its own title page).
    /// A title page of the book itself holds more or different text and stays.
    /// </summary>
    public static bool Matches(SectionNode? section, BookContent content, string? annotation) {
        if (section is not { Children.Count: 0 }) return false;
        if (section.Blocks.Count == 0) return true;

        var blocks = section.Blocks.ToList();
        if (blocks[0] is not HeadingBlock heading || !SameText(PlainText(heading.Inlines), content.Title)) return false;
        blocks.RemoveAt(0);

        if (blocks.Count > 0 && blocks[0] is SubtitleBlock author && SameText(PlainText(author.Inlines), content.Author))
            blocks.RemoveAt(0);

        return blocks.Count == 0 || IsAnnotation(blocks, annotation);
    }

    // The reader puts an empty line before the annotation, which consists of paragraphs.
    private static bool IsAnnotation(List<ContentBlock> blocks, string? annotation) {
        if (string.IsNullOrWhiteSpace(annotation) || blocks[0] is not EmptyLineBlock) return false;

        var paragraphs = blocks.Skip(1).ToList();
        if (paragraphs.Count == 0 || paragraphs.Any(block => block is not (ParagraphBlock or EmptyLineBlock))) return false;

        var first = paragraphs.OfType<ParagraphBlock>().FirstOrDefault();
        if (first is null) return false;

        var probe = Letters(PlainText(first.Inlines));
        probe = probe[..Math.Min(probe.Length, AnnotationProbeLength)];

        return probe.Length > 0 && Letters(annotation).Contains(probe, StringComparison.Ordinal);
    }

    private static bool SameText(string text, string? other) =>
        !string.IsNullOrWhiteSpace(other) && Letters(text) == Letters(other);

    // Case, spaces and punctuation differ between the page and the metadata, so only letters and digits are compared.
    private static string Letters(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    private static string PlainText(IEnumerable<ContentInline> inlines) =>
        string.Concat(inlines.Select(inline => inline switch {
            TextRun text => text.Text,
            StyledSpan span => PlainText(span.Children),
            LinkSpan link => PlainText(link.Children),
            NoteReference note => PlainText(note.Label),
            _ => " "
        }));
}
