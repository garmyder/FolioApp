// Folio.Formats.Mobi/MobiFormatModule.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Mobi.Kf8.Writing;

namespace Folio.Formats.Mobi;

/// <summary>Entry point of the MOBI / AZW / AZW3 format module: metadata for all files, content for KF8 books, EPUB to AZW3 conversion.</summary>
public sealed class MobiFormatModule : IFormatModule {
    private readonly object[] _capabilities = [new MobiMetadataReader(), new MobiContentReader(), new Kf8Converter()];

    public string Id => "folio.formats.mobi";
    public string Name => "MOBI / AZW / AZW3";

    public IReadOnlyList<FormatDescriptor> Formats { get; } = [
        new(FormatId.From("mobi"), "MOBI", [".mobi"]),
        new(FormatId.From("azw"), "AZW", [".azw"]),
        new(FormatId.From("azw3"), "AZW3 (KF8)", [".azw3"])
    ];

    public T? GetCapability<T>() where T : class => _capabilities.OfType<T>().FirstOrDefault();
}
