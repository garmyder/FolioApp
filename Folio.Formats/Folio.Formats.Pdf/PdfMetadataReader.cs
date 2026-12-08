// Folio.Formats.Pdf/PdfMetadataReader.cs

using Folio.Formats.Abstractions;
using UglyToad.PdfPig;

namespace Folio.Formats.Pdf;

/// <summary>
/// Reads PDF document metadata (Info dictionary, XMP fallback). Page content is never touched.
/// </summary>
internal sealed class PdfMetadataReader : IMetadataReader {
    public Task<FormatMetadata> ReadMetadataAsync(Stream content, string fileName, CancellationToken ct = default) =>
        // PdfPig is synchronous; offload to the thread pool so the parallel import pipeline is not blocked.
        Task.Run(() => Read(content), ct);

    private static FormatMetadata Read(Stream content) {
        using var pdf = PdfDocument.Open(content);
        var info = pdf.Information;
        var xmp = XmpMetadata.From(pdf);

        // The Info dictionary comes first (classic, most common); XMP is the fallback for PDFs
        // that only populate the modern metadata packet (LibreOffice, web exporters).
        var author = Clean(info.Author);

        return new FormatMetadata(
            Title: Clean(info.Title) ?? xmp.First(XmpMetadata.Dc + "title"),
            Authors: author is null ? xmp.Values(XmpMetadata.Dc + "creator") : AsList(author),
            Genres: AsList(Clean(info.Subject)),
            Language: xmp.First(XmpMetadata.Dc + "language"),
            SeriesName: null,
            SeriesNumber: null,
            Annotation: null,
            Published: Clean(info.CreationDate) ?? xmp.First(XmpMetadata.Basic + "CreateDate"),
            Isbn: null,
            CoverBytes: null,
            CoverMimeType: null);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static IReadOnlyList<string> AsList(string? value) {
        if (value is null) return [];
        return [value];
    }
}
