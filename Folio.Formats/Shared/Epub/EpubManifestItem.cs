// Folio.Formats/Shared/Epub/EpubManifestItem.cs

namespace Folio.Formats.Shared.Epub;

/// <summary>An item of the OPF manifest: its id, the normalized archive path, the declared media type and the properties.</summary>
internal sealed record EpubManifestItem(string Id, string Path, string MediaType, string Properties) {
    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp"];

    public bool HasProperty(string property) =>
        Properties.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(property);

    public bool IsImage =>
        MediaType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
        || ImageExtensions.Any(extension => Path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

    public bool IsStylesheet => string.Equals(MediaType, "text/css", StringComparison.OrdinalIgnoreCase);
}
