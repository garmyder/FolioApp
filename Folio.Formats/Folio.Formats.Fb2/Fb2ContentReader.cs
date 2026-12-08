// Folio.Formats.Fb2/Fb2ContentReader.cs

using System.Xml;
using System.Xml.Linq;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using static Folio.Formats.Shared.ChapterSlicer;
using static Folio.Formats.Shared.TextNormalizer;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Fb2;

/// <summary>Reads the text of FictionBook 2 files: sections become chapters, binaries become image resources.</summary>
internal sealed class Fb2ContentReader : IContentReader {
    private const string FrontMatterTitle = "Title page";
    private const string UntitledSection = "(untitled)";

    public Task<BookContent> ReadContentAsync(Stream content, string fileName, CancellationToken ct = default) =>
        // XML parsing is synchronous and CPU-bound; offload it so the caller's context is not blocked.
        Task.Run(() => Read(content, fileName, ct), ct);

    // ── Document level ───────────────────────────────────────────────────

    private static BookContent Read(Stream content, string fileName, CancellationToken ct) {
        var root = Load(content).Root ?? throw new InvalidDataException("The FB2 file has no root element.");
        var info = Child(Child(root, "description"), "title-info");

        var title = Child(info, "book-title")?.Value.Trim();
        var author = ReadAuthors(info);
        var images = ReadBinaries(root);

        var bodies = Children(root, "body").ToList();
        var body = bodies.FirstOrDefault(b => b.Attribute("name") is null) ?? bodies.FirstOrDefault()
            ?? throw new InvalidDataException("The FB2 file has no body.");

        var sections = Children(body, "section").ToList();

        // Blocks placed directly in the body (epigraphs, images, or the whole text when there are no sections).
        var loose = body.Elements()
            .Where(e => Local(e) is not ("section" or "title"))
            .SelectMany(e => ConvertBlock(e))
            .ToList();

        var chapters = new List<Chapter>();
        var toc = new List<TocEntry>();

        var front = BuildFrontMatter(title, author, info, images);
        if (sections.Count > 0) front.AddRange(loose);
        if (front.Count > 0)
            toc.Add(new TocEntry(FrontMatterTitle, AddChapters(chapters, FrontMatterTitle, front), []));

        if (sections.Count == 0 && loose.Count > 0)
            toc.Add(new TocEntry(UntitledSection, AddChapters(chapters, UntitledSection, loose), []));

        foreach (var section in sections) {
            ct.ThrowIfCancellationRequested();
            if (ReadSection(section, chapters, level: 1) is { } entry)
                toc.Add(entry);
        }

        if (chapters.Count == 0)
            throw new InvalidDataException("The FB2 file contains no readable text.");

        return new BookContent(
            string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title,
            author,
            Child(info, "lang")?.Value.Trim(),
            chapters,
            toc,
            new DictionaryBookResources(images),
            ReadNotes(root));
    }

    private static XDocument Load(Stream content) {
        using var reader = XmlReader.Create(content, new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit,
            CheckCharacters = false
        });

        // Whitespace is preserved because it is significant between inline elements.
        return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
    }

    // ── Metadata, binaries, notes ────────────────────────────────────────

    private static string? ReadAuthors(XElement? info) {
        var names = Children(info, "author")
            .Select(author => {
                var fullName = string.Join(' ', new[] { "first-name", "middle-name", "last-name" }
                    .Select(part => Child(author, part)?.Value.Trim())
                    .Where(value => !string.IsNullOrEmpty(value)));

                return fullName.Length > 0 ? fullName : Child(author, "nickname")?.Value.Trim() ?? string.Empty;
            })
            .Where(name => name.Length > 0)
            .ToList();

        return names.Count > 0 ? string.Join(", ", names) : null;
    }

    private static Dictionary<string, byte[]> ReadBinaries(XElement root) {
        var result = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        foreach (var binary in Children(root, "binary")) {
            var id = binary.Attribute("id")?.Value;
            if (string.IsNullOrEmpty(id)) continue;

            try {
                // Base64 whitespace (line breaks) is ignored by the decoder.
                result[id] = Convert.FromBase64String(binary.Value);
            } catch (FormatException) {
                // Corrupt image data: the image is simply skipped.
            }
        }

        return result;
    }

    private static Dictionary<string, string> ReadNotes(XElement root) {
        var notes = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var body in Children(root, "body").Where(b => b.Attribute("name")?.Value is "notes" or "comments")) {
            foreach (var section in body.Descendants().Where(e => Local(e) == "section")) {
                var id = section.Attribute("id")?.Value;
                if (string.IsNullOrEmpty(id)) continue;

                notes[id] = string.Join(' ', section.Elements()
                    .Where(e => Local(e) == "p")
                    .Select(p => Collapse(p.Value).Trim()));
            }
        }

        return notes;
    }

    private static List<ContentBlock> BuildFrontMatter(
        string? title, string? author, XElement? info, Dictionary<string, byte[]> images) {
        var blocks = new List<ContentBlock>();

        var coverImage = Child(Child(info, "coverpage"), "image");
        if (coverImage is not null && ResourceId(coverImage) is { } coverId && images.ContainsKey(coverId))
            blocks.Add(new ImageBlock(coverId));

        if (!string.IsNullOrWhiteSpace(title))
            blocks.Add(new HeadingBlock(1, [new TextRun(title.Trim())]));

        if (!string.IsNullOrWhiteSpace(author))
            blocks.Add(new SubtitleBlock([new TextRun(author)]));

        var annotation = Child(info, "annotation");
        if (annotation is not null) {
            blocks.Add(EmptyLineBlock.Instance);
            blocks.AddRange(ConvertChildren(annotation));
        }

        return blocks;
    }

    // ── Sections ─────────────────────────────────────────────────────────

    /// <summary>
    /// Reads a section recursively. Own content becomes chapters in document order; subsections
    /// follow as further chapters. Returns the TOC entry pointing at the first produced chapter.
    /// </summary>
    private static TocEntry? ReadSection(XElement section, List<Chapter> chapters, int level) {
        var (titleText, titleInlines) = ReadTitle(section);
        var label = titleText.Length > 0 ? titleText : UntitledSection;
        var heading = titleInlines.Count > 0 ? new HeadingBlock(Math.Min(level, 3), titleInlines) : null;

        var pending = new List<ContentBlock>();
        var children = new List<TocEntry>();
        var firstChapter = -1;
        var headingPending = heading is not null;

        void Flush() {
            // A title followed directly by subsections becomes its own title page.
            if (headingPending) {
                pending.Insert(0, heading!);
                headingPending = false;
            }

            if (pending.Count == 0) return;

            var index = AddChapters(chapters, label, pending);
            if (firstChapter < 0) firstChapter = index;
            pending.Clear();
        }

        foreach (var element in section.Elements()) {
            switch (Local(element)) {
                case "title":
                    break;

                case "section":
                    Flush();
                    if (ReadSection(element, chapters, level + 1) is not { } child) break;

                    children.Add(child);
                    if (firstChapter < 0) firstChapter = child.ChapterIndex;
                    break;

                default:
                    pending.AddRange(ConvertBlock(element));
                    break;
            }
        }

        Flush();
        return firstChapter < 0 ? null : new TocEntry(label, firstChapter, children);
    }

    private static (string Text, List<ContentInline> Inlines) ReadTitle(XElement owner) {
        var titleElement = Child(owner, "title");
        if (titleElement is null) return (string.Empty, new List<ContentInline>());

        var paragraphs = titleElement.Elements()
            .Where(e => Local(e) == "p" && Collapse(e.Value).Trim().Length > 0)
            .ToList();

        // A title without paragraphs (malformed FB2) is read as plain text.
        if (paragraphs.Count == 0)
            return (Collapse(titleElement.Value).Trim(), ReadBlockInlines(titleElement));

        // Every title paragraph is a separate line in the heading, but a single line in the table of contents.
        var inlines = new List<ContentInline>();
        foreach (var paragraph in paragraphs) {
            if (inlines.Count > 0) inlines.Add(LineBreakInline.Instance);
            inlines.AddRange(ReadBlockInlines(paragraph));
        }

        var text = string.Join(' ', paragraphs.Select(p => Collapse(p.Value).Trim()));
        return (text, inlines);
    }

    // ── Blocks ───────────────────────────────────────────────────────────

    private static List<ContentBlock> ConvertChildren(XElement parent) =>
        parent.Elements().SelectMany(e => ConvertBlock(e)).ToList();

    private static IEnumerable<ContentBlock> ConvertBlock(XElement element) {
        switch (Local(element)) {
            case "p":
                yield return new ParagraphBlock(ReadBlockInlines(element));
                break;

            case "empty-line":
                yield return EmptyLineBlock.Instance;
                break;

            case "subtitle":
                yield return new SubtitleBlock(ReadBlockInlines(element));
                break;

            case "text-author":
            case "date":
                yield return new TextAuthorBlock(ReadBlockInlines(element));
                break;

            case "image":
                if (ResourceId(element) is { } imageId)
                    yield return new ImageBlock(imageId);
                break;

            case "title":
                // Titles nested in poems and tables are shown as subtitles; section titles are read separately.
                foreach (var paragraph in element.Elements().Where(e => Local(e) == "p"))
                    yield return new SubtitleBlock(ReadBlockInlines(paragraph));
                break;

            case "stanza":
                yield return new StanzaBlock(element.Elements()
                    .Where(e => Local(e) == "v")
                    .Select(line => ReadBlockInlines(line))
                    .ToList());
                break;

            case "poem":
                yield return new QuoteBlock(QuoteKind.Poem, ConvertChildren(element));
                break;

            case "epigraph":
                yield return new QuoteBlock(QuoteKind.Epigraph, ConvertChildren(element));
                break;

            case "cite":
                yield return new QuoteBlock(QuoteKind.Cite, ConvertChildren(element));
                break;

            case "table":
                // Tables are flattened: one paragraph per row, cells separated by a bar.
                foreach (var row in element.Descendants().Where(e => Local(e) == "tr")) {
                    var cells = row.Elements().Select(cell => Collapse(cell.Value).Trim());
                    yield return new ParagraphBlock([new TextRun(string.Join(" | ", cells))]);
                }
                break;
        }
    }

    // ── Inlines ──────────────────────────────────────────────────────────

    /// <summary>Reads the inlines of a block-level element and trims whitespace at its edges.</summary>
    private static List<ContentInline> ReadBlockInlines(XElement element) {
        var inlines = ReadInlines(element);
        TrimEdges(inlines);
        return inlines;
    }

    // Edge whitespace is NOT trimmed here: inside nested spans it is significant ("very <b>good</b>").
    private static List<ContentInline> ReadInlines(XElement parent) {
        var result = new List<ContentInline>();

        foreach (var node in parent.Nodes()) {
            switch (node) {
                case XText text:
                    var value = Collapse(text.Value);
                    if (value.Length > 0) result.Add(new TextRun(value));
                    break;

                case XElement element:
                    AddInline(result, element);
                    break;
            }
        }

        return result;
    }

    private static void AddInline(List<ContentInline> target, XElement element) {
        switch (Local(element)) {
            case "strong":
                target.Add(new StyledSpan(InlineStyle.Strong, ReadInlines(element)));
                break;
            case "emphasis":
                target.Add(new StyledSpan(InlineStyle.Emphasis, ReadInlines(element)));
                break;
            case "strikethrough":
                target.Add(new StyledSpan(InlineStyle.Strikethrough, ReadInlines(element)));
                break;
            case "sub":
                target.Add(new StyledSpan(InlineStyle.Subscript, ReadInlines(element)));
                break;
            case "sup":
                target.Add(new StyledSpan(InlineStyle.Superscript, ReadInlines(element)));
                break;
            case "code":
                target.Add(new StyledSpan(InlineStyle.Code, ReadInlines(element)));
                break;
            case "style":
                target.AddRange(ReadInlines(element));
                break;
            case "image":
                if (ResourceId(element) is { } id) target.Add(new InlineImage(id));
                break;
            case "a":
                target.Add(ReadLink(element));
                break;
        }
    }

    private static ContentInline ReadLink(XElement element) {
        var href = AttributeValue(element, "href") ?? string.Empty;
        var content = ReadInlines(element);

        return href.StartsWith('#') || element.Attribute("type")?.Value == "note"
            ? new NoteReference(href.TrimStart('#'), content)
            : new LinkSpan(href, content);
    }

    // ── XML helpers ──────────────────────────────────────────────────────

    private static string? ResourceId(XElement element) {
        var id = AttributeValue(element, "href")?.TrimStart('#');
        return string.IsNullOrEmpty(id) ? null : id;
    }
}
