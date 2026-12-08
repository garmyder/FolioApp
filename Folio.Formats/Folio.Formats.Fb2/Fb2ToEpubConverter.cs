// Folio.Formats.Fb2/Fb2ToEpubConverter.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Fb2.Epub;

namespace Folio.Formats.Fb2;

/// <summary>
/// FB2 to EPUB. The book goes through the module's own readers, so every FB2 rule stays in one place:
/// the content reader gives the text, the metadata reader gives the description and the cover.
/// </summary>
internal sealed class Fb2ToEpubConverter(IMetadataReader metadataReader, IContentReader contentReader) : IFormatConverter {
    private static readonly ConversionRoute Route = new(FormatId.From("fb2"), FormatId.From("epub"));

    public IReadOnlyList<ConversionRoute> Routes { get; } = [Route];

    public async Task ConvertAsync(
        ConversionRoute route, Stream source, string sourceName, Stream destination, CancellationToken ct = default) {
        if (route != Route)
            throw new NotSupportedException($"The FB2 module cannot convert {route}.");

        // Both readers need the whole file, so one buffer serves them.
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, ct);

        var metadata = await metadataReader.ReadMetadataAsync(Rewind(buffer), sourceName, ct);
        var content = await contentReader.ReadContentAsync(Rewind(buffer), sourceName, ct);

        // Rendering and zipping are synchronous and CPU-bound.
        await Task.Run(() => EpubPackageWriter.Write(metadata, content, destination), ct);
    }

    private static MemoryStream Rewind(MemoryStream stream) {
        stream.Position = 0;
        return stream;
    }
}
