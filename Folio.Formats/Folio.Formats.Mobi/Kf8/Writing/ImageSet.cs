// Folio.Formats.Mobi/Kf8/Writing/ImageSet.cs

using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Decides which images of a book are stored and in which order: the order of the image records and of the <c>kindle:embed</c> numbers.</summary>
internal static class ImageSet {
    /// <summary>
    /// Every image of the manifest (also those no page uses), ordered by manifest id as plain strings ("B" before "a", "img10" before "img2"),
    /// without the images whose file is missing and without a second item for the same file.
    /// </summary>
    public static IReadOnlyList<EpubManifestItem> Order(IReadOnlyList<EpubManifestItem> manifest, Func<string, bool>? exists = null) {
        var files = new HashSet<string>(StringComparer.Ordinal);

        return manifest
            .Where(item => item.IsImage && (exists?.Invoke(item.Path) ?? true))
            .OrderBy(item => item.Id, StringComparer.Ordinal)
            .Where(item => files.Add(item.Path))
            .ToList();
    }
}
