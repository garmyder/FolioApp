// Folio.Formats.Mobi/Kf8/Writing/Kf8BookBuilder.cs

using Folio.Formats.Mobi.Kf8.Writing.Markup;
using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Builds a <see cref="Kf8Book"/> from an EPUB: markup, table of contents, style sheets, images and metadata.</summary>
internal static class Kf8BookBuilder {
    /// <param name="fallbackTitle">The title for an EPUB that declares none.</param>
    public static Kf8Book Build(EpubArchive archive, string fallbackTitle = "Book") {
        var package = EpubPackage.Read(archive);

        var images = ImageSet.Order(package.Manifest, archive.Exists);
        var resources = MarkupResources.FromManifest(package.Manifest, archive.Exists);

        var documents = package.Spine
            .Select(item => (item.Path, Text: archive.ReadText(item.Path)))
            .Where(document => document.Text is not null)
            .Select(document => (document.Path, document.Text!))
            .ToList();
        if (documents.Count == 0) throw new InvalidDataException("The EPUB has no readable documents.");

        var flow = MarkupFlowBuilder.Build(documents, resources);
        var toc = TocBuilder.Build(flow.Documents, TocBuilder.Flatten(EpubTocReader.Read(archive, package)), PackageDirectory(archive));
        var indexes = Kf8IndexBuilder.Build(flow, toc);

        var styles = StylesheetFlow.Build(package.Manifest
            .Where(item => item.IsStylesheet && archive.Exists(item.Path))
            .Select(item => archive.ReadText(item.Path)!)
            .ToList());

        var processed = ImageProcessor.Process(archive, images, package.CoverImagePath);

        return new Kf8Book {
            Metadata = Kf8MetadataFactory.Create(package, fallbackTitle),
            Text = (byte[])[.. flow.Bytes, .. styles],
            FlowLengths = styles.Length > 0 ? [flow.Bytes.Length, styles.Length] : [flow.Bytes.Length],
            Skeleton = indexes.Skeleton,
            Fragments = indexes.Fragments,
            Ncx = indexes.Ncx,
            FragmentCncx = indexes.FragmentCncx,
            NcxCncx = indexes.NcxCncx,
            Images = processed.Records,
            CoverIndex = processed.CoverIndex,
            Thumbnail = processed.Thumbnail
        };
    }

    private static string PackageDirectory(EpubArchive archive) {
        var path = archive.FindPackagePath();
        var slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path[..slash];
    }
}
