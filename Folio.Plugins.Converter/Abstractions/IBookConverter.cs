// Folio.Plugins.Converter/Abstractions/IBookConverter.cs

using Folio.Contracts;

namespace Folio.Plugins.Converter.Abstractions;

/// <summary>A single conversion capability: source format to target format.</summary>
public readonly record struct ConversionRoute(BookFormat From, BookFormat To);

/// <summary>Converts a book file between formats; one instance may expose several routes.</summary>
public interface IBookConverter {
    string Id { get; }
    string DisplayName { get; }

    /// <summary>Higher value wins when several converters offer the same route.</summary>
    int Priority { get; }

    /// <summary>True when the converter is enabled and its executable is found.</summary>
    bool IsAvailable { get; }

    IReadOnlyList<ConversionRoute> Routes { get; }

    Task ConvertAsync(ConversionRoute route, string sourcePath, string destinationPath, CancellationToken ct = default);
}
