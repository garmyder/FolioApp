// Folio.Formats.Mobi/Kf8/Writing/Kf8Converter.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Capability: converts an EPUB into an AZW3 (KF8) book without external programs. The table of contents of the result
/// is flat: nested entries are listed one after another.
/// </summary>
internal sealed class Kf8Converter : IFormatConverter {
    private static readonly ConversionRoute EpubToAzw3 = new(FormatId.From("epub"), FormatId.From("azw3"));

    public IReadOnlyList<ConversionRoute> Routes { get; } = [EpubToAzw3];

    public async Task ConvertAsync(ConversionRoute route, Stream source, string sourceName, Stream destination, CancellationToken ct = default) {
        if (route != EpubToAzw3) throw new NotSupportedException($"The conversion {route} is not supported.");

        ct.ThrowIfCancellationRequested();

        // Compression and markup processing are synchronous and CPU-bound; keep them off the caller's context.
        var file = await Task.Run(() => {
            using var archive = EpubArchive.OpenCopy(source);
            return Kf8Assembler.Assemble(Kf8BookBuilder.Build(archive, Path.GetFileNameWithoutExtension(sourceName)));
        }, ct);

        await destination.WriteAsync(file, ct);
    }
}
