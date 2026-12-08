// Folio.Formats.Abstractions/IFormatConverter.cs

namespace Folio.Formats.Abstractions;

/// <summary>A conversion direction: books of <see cref="From"/> are turned into books of <see cref="To"/>.</summary>
public readonly record struct ConversionRoute(FormatId From, FormatId To) {
    public override string ToString() => $"{From} -> {To}";
}

/// <summary>
/// Capability: converts books between formats without external programs. A module may offer several routes.
/// Implementations are stateless and thread-safe.
/// </summary>
/// <remarks>
/// A module that provides this capability must also register at least one format,
/// because converters are discovered through the module that handles a format.
/// </remarks>
public interface IFormatConverter {
    /// <summary>The directions this converter can perform.</summary>
    IReadOnlyList<ConversionRoute> Routes { get; }

    /// <summary>
    /// Converts the book along one of <see cref="Routes"/>. A failure throws and leaves the destination undefined,
    /// so the caller must discard it.
    /// </summary>
    /// <param name="route">Format conversion directions</param>
    /// <param name="source">A readable stream positioned at 0; its ownership stays with the caller.</param>
    /// <param name="sourceName">Name or virtual path of the source file, used only for fallbacks such as a missing title.</param>
    /// <param name="destination">A writable stream; the converter never closes it.</param>
    Task ConvertAsync(
        ConversionRoute route, Stream source, string sourceName, Stream destination, CancellationToken ct = default);
}
