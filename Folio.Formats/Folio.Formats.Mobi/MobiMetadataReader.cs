// Folio.Formats.Mobi/MobiMetadataReader.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Mobi.Container;

namespace Folio.Formats.Mobi;

/// <summary>The metadata capability: headers, EXTH and the cover record only, no decompression of the text.</summary>
internal sealed class MobiMetadataReader : IMetadataReader {
    private static readonly FormatMetadata Empty = new(null, [], [], null, null, null, null, null, null, null, null);

    public Task<FormatMetadata> ReadMetadataAsync(Stream content, string fileName, CancellationToken ct = default) {
        // Fully synchronous binary reading: no real async work, so no Task.Run is needed.
        try {
            var metadata = MobiReader.ReadMetadata(StreamBytes.ReadAll(content));

            return Task.FromResult(new FormatMetadata(
                Title: string.IsNullOrWhiteSpace(metadata.Title) ? null : metadata.Title,
                Authors: metadata.Authors,
                Genres: metadata.Subjects,
                Language: metadata.Language,
                SeriesName: metadata.SeriesName,
                SeriesNumber: metadata.SeriesNumber,
                Annotation: metadata.Description,
                Published: metadata.Published,
                Isbn: metadata.Isbn,
                CoverBytes: metadata.Cover?.Data.ToArray(),
                CoverMimeType: metadata.Cover?.MimeType));
        } catch (MobiFormatException) {
            // Not a readable container: the book is still imported, just without metadata.
            return Task.FromResult(Empty);
        }
    }
}
