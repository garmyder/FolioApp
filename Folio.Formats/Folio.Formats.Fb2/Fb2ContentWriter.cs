// Folio.Formats.Fb2/Fb2ContentWriter.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Fb2.Epub;
using Folio.Formats.Fb2.Writing;

namespace Folio.Formats.Fb2;

/// <summary>
/// Writes any book that a content reader has read as FB2. Together with the readers of the other modules
/// it provides every route that ends in FB2.
/// </summary>
internal sealed class Fb2ContentWriter : IContentWriter {
    private static readonly FormatId Fb2 = FormatId.From("fb2");

    public IReadOnlyList<FormatId> Targets { get; } = [Fb2];

    public async Task WriteAsync(
        FormatId target, FormatMetadata metadata, BookContent content, Stream destination, CancellationToken ct = default) {
        if (target != Fb2)
            throw new NotSupportedException($"The FB2 module cannot write {target}.");

        // Rendering and serialization are synchronous and CPU-bound.
        var bytes = await Task.Run(() => EpubXml.ToBytes(Fb2DocumentWriter.Create(metadata, content)), ct);
        await destination.WriteAsync(bytes, ct);
    }
}
