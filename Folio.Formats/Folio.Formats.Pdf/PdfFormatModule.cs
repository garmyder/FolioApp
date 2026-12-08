// Folio.Formats.Pdf/PdfFormatModule.cs

using Folio.Formats.Abstractions;

namespace Folio.Formats.Pdf;

/// <summary>
/// PDF format module: contributes the .pdf format and its metadata reader.
/// </summary>
public sealed class PdfFormatModule : IFormatModule {
    private readonly object[] _capabilities = [new PdfMetadataReader()];

    public string Id => "folio.formats.pdf";

    public string Name => "PDF";

    public IReadOnlyList<FormatDescriptor> Formats { get; } =
        [new(FormatId.From(".pdf"), "PDF", [".pdf"])];

    public T? GetCapability<T>() where T : class =>
        _capabilities.OfType<T>().FirstOrDefault();
}
