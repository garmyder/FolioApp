// Folio.Formats.Abstractions/FormatRegistryExtensions.cs

namespace Folio.Formats.Abstractions;

/// <summary>Lookup of converters across all registered modules.</summary>
public static class FormatRegistryExtensions {
    /// <summary>The explicit converters of all modules; a module that handles several formats is counted once.</summary>
    public static IReadOnlyList<IFormatConverter> GetConverters(this IFormatRegistry registry) => [
        .. registry.Formats
            .Select(format => registry.GetCapability<IFormatConverter>(format.Id))
            .OfType<IFormatConverter>()
            .Distinct()
    ];

    /// <summary>
    /// Every route the registry can perform: the routes of explicit converters plus the routes synthesized
    /// from the readers of one module and the writers of another.
    /// </summary>
    public static IReadOnlyList<ConversionRoute> GetConversionRoutes(this IFormatRegistry registry) => [
        .. registry.GetConverters()
            .SelectMany(converter => converter.Routes)
            .Concat(registry.GetChainRoutes())
            .Distinct()
    ];

    /// <summary>
    /// The converter that performs the route, or null when no module offers it.
    /// An explicit converter wins over a chain of reader and writer, because it knows its formats better.
    /// </summary>
    public static IFormatConverter? FindConverter(this IFormatRegistry registry, ConversionRoute route) =>
        registry.GetConverters().FirstOrDefault(converter => converter.Routes.Contains(route))
        ?? CreateChain(registry, route);

    // Every pair of formats is probed with the same factory that serves the lookup, so the lists cannot disagree.
    private static IEnumerable<ConversionRoute> GetChainRoutes(this IFormatRegistry registry) =>
        registry.Formats
            .SelectMany(source => registry.Formats.Select(target => new ConversionRoute(source.Id, target.Id)))
            .Where(route => CreateChain(registry, route) is not null);

    private static ContentChainConverter? CreateChain(IFormatRegistry registry, ConversionRoute route) {
        if (route.From == route.To) return null;

        var writer = registry.GetCapability<IContentWriter>(route.To);
        if (writer is null || !writer.Targets.Contains(route.To)) return null;

        var metadataReader = registry.GetCapability<IMetadataReader>(route.From);
        var contentReader = registry.GetCapability<IContentReader>(route.From);

        return metadataReader is null || contentReader is null
            ? null
            : new ContentChainConverter(route, metadataReader, contentReader, writer);
    }
}
