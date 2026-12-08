// Folio.Plugins.Converter/IFb2Converter.cs

namespace Folio.Plugins.Converter;

/// <summary>
/// Converts a source FB2 file into another ebook format via an external tool.
/// </summary>
internal interface IFb2Converter {
    string TargetFormatLabel { get; } // "EPUB", "AZW3" — used in menu labels and error messages
    string TargetExtension { get; } // includes leading dot, e.g. ".epub"

    /// <summary>False when the backing executable path is unset or missing on disk.</summary>
    bool IsAvailable { get; }

    Task ConvertAsync(string sourceFb2Path, string destinationPath, CancellationToken ct = default);
}
