// Folio.Formats.Abstractions/FormatMetadata.cs

namespace Folio.Formats.Abstractions;

/// <summary>Bibliographic data read from a book file. Author names are raw strings: the host parses them.</summary>
public sealed record FormatMetadata(
    string? Title,
    IReadOnlyList<string> Authors,
    IReadOnlyList<string> Genres,
    string? Language,
    string? SeriesName,
    string? SeriesNumber,
    string? Annotation,
    string? Published,
    string? Isbn,
    byte[]? CoverBytes,
    string? CoverMimeType);
