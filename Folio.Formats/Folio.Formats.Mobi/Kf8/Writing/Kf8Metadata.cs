// Folio.Formats.Mobi/Kf8/Writing/Kf8Metadata.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The bibliographic data stored in the EXTH block and the title field of record 0.</summary>
internal sealed record Kf8Metadata {
    public required string Title { get; init; }
    public required IReadOnlyList<string> Authors { get; init; }
    public string Language { get; init; } = "en";
    public string? Date { get; init; }
    public string? Publisher { get; init; }
    public string? Description { get; init; }
    public string? Isbn { get; init; }
    public IReadOnlyList<string> Subjects { get; init; } = [];
    public IReadOnlyList<string> Contributors { get; init; } = [];
    public string? Rights { get; init; }
    public string? SeriesName { get; init; }
    public string? SeriesNumber { get; init; }
}
