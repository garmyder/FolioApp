// Folio.Formats.Fb2/Epub/ImageCatalog.cs

using Folio.Formats.Abstractions.Content;
using Folio.Formats.Shared;

namespace Folio.Formats.Fb2.Epub;

/// <summary>An image stored in the EPUB package; <see cref="Path"/> is relative to the package directory.</summary>
internal sealed record EpubImage(string Path, string MediaType, byte[] Data);

/// <summary>
/// Collects the images that the book actually references. Resources are addressed by id only,
/// so each one is pulled on first use instead of being enumerated.
/// </summary>
internal sealed class ImageCatalog(IBookResources resources) {
    private static readonly Dictionary<string, string> Extensions = new() {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/gif"] = ".gif",
        ["image/webp"] = ".webp"
    };

    private readonly Dictionary<string, EpubImage?> _byId = new(StringComparer.Ordinal);
    private readonly List<EpubImage> _items = [];

    public IReadOnlyList<EpubImage> Items => _items;

    /// <summary>Returns the package path of the image, or null when it is missing or not an EPUB image type.</summary>
    public string? Register(string resourceId) {
        if (!_byId.TryGetValue(resourceId, out var image)) {
            image = Load(resourceId);
            _byId[resourceId] = image;
            if (image is not null) _items.Add(image);
        }

        return image?.Path;
    }

    /// <summary>Registers the cover, reusing the copy that is already in the text when the bytes are identical.</summary>
    public EpubImage? AddCover(byte[]? data) {
        if (data is not { Length: > 0 }) return null;

        var existing = _items.FirstOrDefault(item => item.Data.AsSpan().SequenceEqual(data));
        if (existing is not null) return existing;

        var cover = Create(data, "cover");
        if (cover is not null) _items.Add(cover);

        return cover;
    }

    /// <summary>
    /// Registers the cover and tells whether the picture that opens the text is that same cover. The cover travels in the
    /// metadata of the file, so a writer drops the duplicate from the first page.
    /// </summary>
    public (EpubImage? Cover, bool OpensText) AddCover(byte[]? data, IEnumerable<ContentBlock> openingBlocks) {
        var openingPath = openingBlocks.FirstOrDefault() is ImageBlock opening ? Register(opening.ResourceId) : null;
        var cover = AddCover(data);

        return (cover, cover is not null && cover.Path == openingPath);
    }

    private EpubImage? Load(string resourceId) =>
        resources.GetResource(resourceId) is { Length: > 0 } data ? Create(data, $"img{_items.Count + 1:D4}") : null;

    private static EpubImage? Create(byte[] data, string name) {
        // The content type declared in an FB2 file is often wrong, so the signature decides.
        if (ImageMimeType.Sniff(data) is not { } mediaType || !Extensions.TryGetValue(mediaType, out var extension))
            return null;

        return new EpubImage($"images/{name}{extension}", mediaType, data);
    }
}
