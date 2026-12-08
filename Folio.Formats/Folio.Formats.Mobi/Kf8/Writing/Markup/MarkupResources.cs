// Folio.Formats.Mobi/Kf8/Writing/Markup/MarkupResources.cs

using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>The style sheets and images of a book as the markup refers to them, by normalized archive path.</summary>
/// <param name="Stylesheets">Every style sheet of the book: they are merged into one flow, so each link points at that flow.</param>
/// <param name="ImageNumbers">The 1-based number of each image: its position in the image records.</param>
internal sealed record MarkupResources(IReadOnlySet<string> Stylesheets, IReadOnlyDictionary<string, int> ImageNumbers) {
    public static readonly MarkupResources None = new(new HashSet<string>(), new Dictionary<string, int>());

    /// <summary>The images are numbered in the order of their manifest ids, which is the order of the image records.</summary>
    /// <param name="exists">Tells whether a file is in the archive; items whose file is missing are left out (null: all exist).</param>
    public static MarkupResources FromManifest(IReadOnlyList<EpubManifestItem> manifest, Func<string, bool>? exists = null) {
        var stylesheets = manifest
            .Where(item => item.IsStylesheet && (exists?.Invoke(item.Path) ?? true))
            .Select(item => item.Path)
            .ToHashSet(StringComparer.Ordinal);

        var images = ImageSet.Order(manifest, exists)
            .Select((item, index) => (item.Path, Number: index + 1))
            .ToDictionary(image => image.Path, image => image.Number, StringComparer.Ordinal);

        return new MarkupResources(stylesheets, images);
    }
}
