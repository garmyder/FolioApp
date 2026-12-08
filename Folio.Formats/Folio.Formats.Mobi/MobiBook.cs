// Folio.Formats.Mobi/MobiBook.cs

namespace Folio.Formats.Mobi;

public enum ImageKind { Jpeg, Png, Gif, Bmp }

/// <summary>An embedded image, addressed 1-based from the first image record (as KF8 markup does).</summary>
public sealed record MobiResource(int Index, ImageKind Kind, ReadOnlyMemory<byte> Data) {
    public string MimeType => Kind switch {
        ImageKind.Jpeg => "image/jpeg",
        ImageKind.Png => "image/png",
        ImageKind.Gif => "image/gif",
        _ => "image/bmp"
    };
}

/// <summary>Bibliographic data of a book; reading it never decompresses the text.</summary>
public sealed record MobiMetadata(
    string Title,
    IReadOnlyList<string> Authors,
    string? Publisher,
    string? Description,
    string? Isbn,
    string? Published,
    string? Rights,
    string? Language,
    IReadOnlyList<string> Subjects,
    string? Asin,
    string? SeriesName,
    string? SeriesNumber,
    MobiResource? Cover);

/// <summary>A fully decoded book: metadata, markup flows and embedded images.</summary>
/// <param name="Html">The main markup flow in reading order.</param>
/// <param name="Flows">Auxiliary KF8 flows (stylesheets, SVG).</param>
public sealed record MobiBook(
    MobiMetadata Metadata,
    string FormatName,
    string CompressionName,
    string EncodingName,
    string Html,
    IReadOnlyList<string> Flows,
    IReadOnlyDictionary<int, MobiResource> Resources);
