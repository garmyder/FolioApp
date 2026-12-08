// Folio.Formats.Mobi/MobiContentReader.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Mobi.Container;
using Folio.Formats.Mobi.Index;
using Folio.Formats.Mobi.Kf8;
using Folio.Formats.Mobi.Resources;
using Folio.Formats.Mobi.Text;
using Folio.Formats.Shared.Markup;

namespace Folio.Formats.Mobi;

/// <summary>
/// The content capability for KF8 books (AZW3 and the KF8 half of dual-format MOBI files): the documents are
/// reassembled from the skeleton and fragment tables and handed to the shared markup builder.
/// </summary>
internal sealed class MobiContentReader : IContentReader {
    public Task<BookContent> ReadContentAsync(Stream content, string fileName, CancellationToken ct = default) =>
        // Decompression and XML parsing are synchronous and CPU-bound; offload them so the caller's context is not blocked.
        Task.Run(() => Read(content, fileName, ct), ct);

    private static BookContent Read(Stream content, string fileName, CancellationToken ct) {
        var file = MobiFile.Open(StreamBytes.ReadAll(content));
        var header = file.Header;

        // MOBI 6 markup is not XHTML and links by byte offsets; it needs a different reader.
        if (!header.IsKf8)
            throw new NotSupportedException("Only KF8 books (AZW3 and dual-format MOBI) can be read as text; this is an older MOBI file.");

        ct.ThrowIfCancellationRequested();
        var flows = FlowSplitter.Split(file.Database, header, TextDecompressor.Decompress(file.Database, header));

        var skeletons = IndexReader.Read(file.Database, header.SkeletonIndex, header.Codepage);
        var fragments = IndexReader.Read(file.Database, header.FragmentIndex, header.Codepage);
        var parts = Kf8Parts.Assemble(flows[0], skeletons, fragments);

        // Every position the book refers to is located first; only then are the missing element ids injected into the documents.
        var anchors = new Kf8Anchors(parts, header.Codepage);
        var toc = ReadToc(file, header, anchors);
        var links = Kf8LinkMap.Build(parts, fragments, anchors);

        var source = new Kf8Source(anchors.Apply(), header.Codepage, ResourceLoader.Load(file.Database, header), links);
        var metadata = MetadataBuilder.Build(file);

        var book = new MarkupBook(
            metadata.Title,
            metadata.Authors.Count > 0 ? string.Join(", ", metadata.Authors) : null,
            metadata.Language,
            metadata.Description,
            [.. parts.Select((_, index) => new SpineItem(Kf8Source.PartPath(index), Linear: true))],
            metadata.Cover is { } cover ? Kf8Source.ResourcePath(cover) : null,
            SkippedPaths: [],
            Toc: toc);

        return MarkupBookBuilder.Build(source, book, fileName, ct);
    }

    // The table of contents is optional: a damaged or absent NCX falls back to the builder's one-entry-per-document list.
    private static IReadOnlyList<RawTocEntry> ReadToc(MobiFile file, MobiHeader header, Kf8Anchors anchors) {
        try {
            return Kf8Toc.Build(IndexReader.Read(file.Database, header.NcxIndex, header.Codepage), anchors);
        } catch (MobiFormatException) {
            return [];
        }
    }
}
