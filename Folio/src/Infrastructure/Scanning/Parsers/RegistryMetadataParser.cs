// src/Infrastructure/Scanning/Parsers/RegistryMetadataParser.cs

using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Formats.Abstractions;

namespace Folio.Infrastructure.Scanning.Parsers;

/// <summary>Serves every format that a module provides through the format registry.</summary>
internal sealed class RegistryMetadataParser(IFormatRegistry registry) : IMetadataParser {
    public bool CanParse(string extension) =>
        registry.Match("book" + (extension.StartsWith('.') ? extension : "." + extension))?.Module
            .GetCapability<IMetadataReader>() is not null;

    public async Task<BookMetadata> ParseAsync(string filePath, Stream content, CancellationToken ct = default) {
        var reader = registry.Match(filePath)?.Module.GetCapability<IMetadataReader>()
                     ?? throw new NotSupportedException($"No metadata reader is registered for '{filePath}'.");

        var metadata = await reader.ReadMetadataAsync(content, filePath, ct);

        return new BookMetadata(
            Title: string.IsNullOrWhiteSpace(metadata.Title) ? Path.GetFileNameWithoutExtension(filePath) : metadata.Title,
            Authors: metadata.Authors.Select(AuthorNameParser.Parse).ToList(),
            Genres: metadata.Genres.ToList(),
            Language: metadata.Language,
            SeriesName: metadata.SeriesName,
            SeriesNumber: metadata.SeriesNumber,
            Annotation: metadata.Annotation,
            Published: metadata.Published,
            Isbn: metadata.Isbn,
            CoverBytes: metadata.CoverBytes,
            CoverMimeType: metadata.CoverMimeType);
    }
}
