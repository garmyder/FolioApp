// Folio.Core/Domain/BookMetadata.cs

namespace Folio.Core.Domain;

/// <summary>
/// Container holding metadata extracted from a digital book file during scanning.
/// </summary>
public record BookMetadata(
    string Title,
    IReadOnlyList<AuthorMetadata> Authors,
    IReadOnlyList<string> Genres, // Changed from string? Genre to a list of strings/codes
    string? Language,
    string? SeriesName,
    string? SeriesNumber,
    string? Annotation,
    string? Published,
    string? Isbn,
    byte[]? CoverBytes,
    string? CoverMimeType,
    string? Date = null
);
