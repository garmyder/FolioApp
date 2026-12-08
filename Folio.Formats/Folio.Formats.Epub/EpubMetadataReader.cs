// Folio.Formats.Epub/EpubMetadataReader.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Epub.Reading;
using Folio.Formats.Shared;
using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Epub;

/// <summary>
/// The metadata capability: container.xml, the OPF package and the cover entry only. The book text is never read,
/// so the cost of an import does not depend on the size of the book.
/// </summary>
internal sealed class EpubMetadataReader : IMetadataReader {
    // A cover is a few hundred kilobytes; anything near this limit is not a cover.
    private const long MaxCoverBytes = 32L * 1024 * 1024;

    public Task<FormatMetadata> ReadMetadataAsync(Stream content, string fileName, CancellationToken ct = default) {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Read(content));
    }

    private static FormatMetadata Read(Stream content) {
        // Works directly over the host's stream (no copy); the archive is gone before the host releases the stream.
        using var archive = EpubArchive.Over(content);
        var package = EpubPackage.Read(archive);

        var cover = package.CoverImagePath is { } coverPath ? archive.ReadBytes(coverPath, MaxCoverBytes) : null;
        if (cover is { Length: 0 }) cover = null;

        return new FormatMetadata(
            Title: package.Title,
            Authors: package.Authors,
            Genres: package.Subjects,
            Language: package.Language,
            SeriesName: package.SeriesName,
            SeriesNumber: package.SeriesNumber,
            Annotation: package.Description?.Trim() is { Length: > 0 } annotation ? annotation : null,
            Published: package.Published,
            Isbn: package.Isbn,
            CoverBytes: cover,
            CoverMimeType: cover is null ? null : ImageMimeType.Sniff(cover) ?? package.CoverMediaType ?? "image/jpeg");
    }
}
