// Folio.Formats.Fb2/Writing/Fb2DocumentWriter.cs

using System.Xml.Linq;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Fb2.Epub;
using static Folio.Formats.Fb2.Writing.Fb2Xml;

namespace Folio.Formats.Fb2.Writing;

/// <summary>Assembles a book as a FictionBook 2 document: description, text, notes and images.</summary>
internal static class Fb2DocumentWriter {
    public static XDocument Create(FormatMetadata metadata, BookContent content) {
        var images = new ImageCatalog(content.Resources);
        var notes = new NoteCatalog(content.Notes);
        var renderer = new Fb2BlockRenderer(images, notes);

        // The cover travels in title-info, so the same picture that opens the text is dropped from there.
        var (cover, coverIsLeading) = images.AddCover(metadata.CoverBytes, content.Chapters.FirstOrDefault()?.Blocks ?? []);
        var sections = SectionTreeBuilder.Build(coverIsLeading ? WithoutFirstBlock(content) : content);

        // title-info already carries what the generated title page says.
        if (GeneratedFrontMatter.Matches(sections.FirstOrDefault(), content, metadata.Annotation))
            sections = [.. sections.Skip(1)];

        // Rendering discovers the images and notes that the file has to carry, so it precedes the notes and the binaries.
        var body = El("body", sections.Select(section => renderer.RenderSection(section)));

        return new XDocument(El("FictionBook",
            new XAttribute(XNamespace.Xmlns + "l", XLink),
            Fb2DescriptionBuilder.Build(metadata, content, cover),
            body,
            NotesBody(notes.Items),
            images.Items.Select(image => Binary(image))));
    }

    // Only the blocks of the first chapter matter to the structure, so its cached text length may stay as it was.
    private static BookContent WithoutFirstBlock(BookContent content) {
        var first = content.Chapters[0];

        return content with {
            Chapters = [first with { Blocks = [.. first.Blocks.Skip(1)] }, .. content.Chapters.Skip(1)]
        };
    }

    // Notes live in a separate body; FB2 readers show it as footnotes.
    private static XElement? NotesBody(IReadOnlyList<EpubNote> items) =>
        items.Count == 0
            ? null
            : El("body",
                new XAttribute("name", "notes"),
                items.Select((note, index) => El("section",
                    new XAttribute("id", note.Id),
                    El("title", El("p", (index + 1).ToString())),
                    El("p", EpubXml.Clean(note.Text)))));

    private static XElement Binary(EpubImage image) =>
        El("binary",
            new XAttribute("id", BinaryId(image.Path)),
            new XAttribute("content-type", image.MediaType),
            Convert.ToBase64String(image.Data));
}
