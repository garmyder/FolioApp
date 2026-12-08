// Folio.Formats.Mobi/Kf8/Writing/ImageProcessor.cs

using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The image records of a book, the cover among them and the thumbnail of the cover.</summary>
/// <param name="Thumbnail">Null without a cover, and for a cover that cannot serve as a thumbnail (SVG): then the cover stands in for it.</param>
internal sealed record ProcessedImages(IReadOnlyList<byte[]> Records, int? CoverIndex, byte[]? Thumbnail) {
    public static readonly ProcessedImages None = new([], null, null);
}

/// <summary>
/// Reads the images of a book and prepares them for storing. Images are stored as they are (JPEG files are normalized);
/// big images are not re-encoded, and the thumbnail is a copy of the cover.
/// </summary>
internal static class ImageProcessor {
    public static ProcessedImages Process(EpubArchive archive, IReadOnlyList<EpubManifestItem> images, string? coverPath) {
        if (images.Count == 0) return ProcessedImages.None;

        var records = images.Select(item => JpegNormalizer.Normalize(archive.ReadBytes(item.Path)!)).ToList();

        var cover = coverPath is null ? -1 : images.ToList().FindIndex(item => item.Path == coverPath);
        if (cover < 0) return new ProcessedImages(records, null, null);

        var isVector = images[cover].MediaType.Contains("svg", StringComparison.OrdinalIgnoreCase)
                       || images[cover].Path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase);
        return new ProcessedImages(records, cover, isVector ? null : records[cover]);
    }
}
