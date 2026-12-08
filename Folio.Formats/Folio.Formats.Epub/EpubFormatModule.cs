// Folio.Formats.Epub/EpubFormatModule.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Epub.Reading;

namespace Folio.Formats.Epub;

/// <summary>
/// Entry point of the EPUB / KEPUB format module (a KEPUB is an EPUB with Kobo extensions):
/// metadata and content readers.
/// </summary>
public sealed class EpubFormatModule : IFormatModule {
    private readonly object[] _capabilities = [new EpubMetadataReader(), new EpubContentReader()];

    public string Id => "folio.formats.epub";
    public string Name => "EPUB / KEPUB";

    public IReadOnlyList<FormatDescriptor> Formats { get; } = [
        new(FormatId.From("epub"), "EPUB", [".epub"]),
        new(FormatId.From("kepub"), "KEPUB", [".kepub"])
    ];

    public T? GetCapability<T>() where T : class => _capabilities.OfType<T>().FirstOrDefault();
}
