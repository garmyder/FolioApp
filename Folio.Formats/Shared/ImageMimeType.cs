// Folio.Formats/Shared/ImageMimeType.cs

namespace Folio.Formats.Shared;

/// <summary>Identifies an image by its signature: content types declared in book files are often wrong.</summary>
internal static class ImageMimeType {
    /// <summary>Returns the MIME type for JPEG, PNG, GIF, BMP and WebP signatures, or null when the data is not recognized.</summary>
    public static string? Sniff(ReadOnlySpan<byte> data) => data switch {
        [0x89, 0x50, 0x4E, 0x47, ..] => "image/png",
        [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
        [(byte)'G', (byte)'I', (byte)'F', ..] => "image/gif",
        [(byte)'B', (byte)'M', ..] => "image/bmp",
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P', ..] => "image/webp",
        _ => null
    };
}
