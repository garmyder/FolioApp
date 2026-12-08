// Folio.PluginApi/IFormatApi.cs

using System.IO;
using Folio.Contracts;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;

namespace Folio.PluginApi;

/// <summary>
/// Access to the capabilities of the host's format modules, so that plugins do not carry parsers of their own.
/// </summary>
public interface IFormatApi {
    /// <summary>True when a format module can read the text content of books in the given format.</summary>
    bool CanReadContent(BookFormat format);

    /// <summary>
    /// Reads the full content of a book. The host resolves the physical file (including archive entries)
    /// and releases it before returning, so the content never depends on the file.
    /// </summary>
    Task<BookContent> ReadContentAsync(long bookId, CancellationToken ct = default);

    /// <summary>The conversion routes that format modules perform natively, without external programs.</summary>
    IReadOnlyList<ConversionRoute> ConversionRoutes { get; }

    /// <summary>Converts a book along a native route; throws <see cref="NotSupportedException"/> when no module offers it.</summary>
    Task ConvertAsync(
        ConversionRoute route, Stream source, string sourceName, Stream destination, CancellationToken ct = default);
}
