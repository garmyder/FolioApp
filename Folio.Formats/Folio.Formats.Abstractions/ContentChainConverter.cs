// Folio.Formats.Abstractions/ContentChainConverter.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Abstractions;

/// <summary>
/// Performs one route by chaining the capabilities of two modules: the source module reads the metadata and the text,
/// the target module writes them. Fidelity is limited to what <see cref="FormatMetadata"/> and <see cref="BookContent"/> carry.
/// </summary>
internal sealed class ContentChainConverter(
    ConversionRoute route,
    IMetadataReader metadataReader,
    IContentReader contentReader,
    IContentWriter writer) : IFormatConverter {
    public IReadOnlyList<ConversionRoute> Routes { get; } = [route];

    public async Task ConvertAsync(
        ConversionRoute requested, Stream source, string sourceName, Stream destination, CancellationToken ct = default) {
        if (requested != route)
            throw new NotSupportedException($"This converter performs {route}, not {requested}.");

        // Both readers need the whole file from its start, so a stream that cannot rewind is buffered once.
        await using var buffer = source.CanSeek ? null : await BufferAsync(source, ct);
        var input = buffer ?? source;
        var start = input.Position;

        var metadata = await metadataReader.ReadMetadataAsync(input, sourceName, ct);
        input.Position = start;
        var content = await contentReader.ReadContentAsync(input, sourceName, ct);

        await writer.WriteAsync(route.To, metadata, content, destination, ct);
    }

    private static async Task<MemoryStream> BufferAsync(Stream source, CancellationToken ct) {
        var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        return buffer;
    }
}
