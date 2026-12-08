// Folio.Formats.Mobi/MobiReader.cs

using Folio.Formats.Mobi.Container;
using Folio.Formats.Mobi.Resources;
using Folio.Formats.Mobi.Text;

namespace Folio.Formats.Mobi;

/// <summary>Entry point of the module: reads MOBI, AZW, AZW3 (KF8) and dual-format files.</summary>
public static class MobiReader {
    /// <summary>Reads only the bibliographic data and the cover; cheap enough for library scanning.</summary>
    /// <exception cref="MobiFormatException">The data is not a readable MOBI-family container.</exception>
    public static MobiMetadata ReadMetadata(ReadOnlyMemory<byte> data) =>
        MetadataBuilder.Build(MobiFile.Open(data));

    /// <summary>Reads the whole book including text and images.</summary>
    /// <exception cref="MobiDrmException">The book is encrypted.</exception>
    /// <exception cref="MobiFormatException">The data is not a readable MOBI-family container.</exception>
    public static MobiBook ReadBook(ReadOnlyMemory<byte> data) {
        var file = MobiFile.Open(data);
        var raw = TextDecompressor.Decompress(file.Database, file.Header);
        var flows = FlowSplitter.Split(file.Database, file.Header, raw);

        var codepage = file.Header.Codepage;
        return new MobiBook(
            MetadataBuilder.Build(file),
            file.Header.IsKf8 ? $"KF8 / AZW3 (MOBI v{file.Header.Version})" : $"MOBI v{file.Header.Version}",
            CompressionName(file.Header.Compression),
            codepage == 65001 ? "UTF-8" : $"codepage {codepage}",
            MobiText.Decode(flows[0].Span, codepage),
            flows.Skip(1).Select(flow => MobiText.Decode(flow.Span, codepage)).ToList(),
            ResourceLoader.Load(file.Database, file.Header));
    }

    private static string CompressionName(int compression) => compression switch {
        MobiHeader.CompressionNone => "none",
        MobiHeader.CompressionPalmDoc => "PalmDOC",
        MobiHeader.CompressionHuffCdic => "HUFF/CDIC",
        _ => $"unknown ({compression})"
    };
}
