// Folio.Formats.Fb2/Fb2FormatModule.cs

using System.Text;
using Folio.Formats.Abstractions;

namespace Folio.Formats.Fb2;

/// <summary>
/// FictionBook 2 format module: contributes the .fb2 format with its metadata and content readers
/// the writer that makes FB2 a target of every conversion route, and the conversion to EPUB.
/// </summary>
public sealed class Fb2FormatModule : IFormatModule {
    private readonly object[] _capabilities;

    public Fb2FormatModule() {
        // Required in .NET 5+ for non-Unicode code pages (windows-1251, cp866, ...); shared by every reader of the module.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var metadataReader = new Fb2MetadataReader();
        var contentReader = new Fb2ContentReader();
        _capabilities = [metadataReader, contentReader, new Fb2ContentWriter(), new Fb2ToEpubConverter(metadataReader, contentReader)];
    }

    public string Id => "folio.formats.fb2";

    public string Name => "FB2";

    public IReadOnlyList<FormatDescriptor> Formats { get; } =
        [new(FormatId.From(".fb2"), "FB2", [".fb2"])];

    public T? GetCapability<T>() where T : class =>
        _capabilities.OfType<T>().FirstOrDefault();
}
