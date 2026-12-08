// src/Plugins/FormatModulesApi.cs

using System.IO;
using Folio.Contracts;
using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.PluginApi;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

/// <summary>
/// Gives plugins access to the capabilities of the format modules, resolving book files the same way the host does.
/// </summary>
internal sealed class FormatModulesApi(IServiceScopeFactory scopeFactory, IFormatRegistry registry) : IFormatApi {
    private readonly IFileOrganizerApi _files = new FileOrganizerApi(scopeFactory);

    public bool CanReadContent(BookFormat format) =>
        format != BookFormat.Unknown
        && registry.GetCapability<IContentReader>(FormatId.From(format.ToExtension())) is not null;

    public async Task<BookContent> ReadContentAsync(long bookId, CancellationToken ct = default) {
        // The resolved file may be a temporary extraction from an archive, so reading must finish before it is released.
        await using var resolved = await _files.ResolveBookFileAsync(bookId, ct);

        var reader = registry.Match(resolved.Path)?.Module.GetCapability<IContentReader>()
                     ?? throw new NotSupportedException($"No content reader for '{Path.GetFileName(resolved.Path)}'.");

        var buffer = await File.ReadAllBytesAsync(resolved.Path, ct);
        await using var content = new MemoryStream(buffer, writable: false);
        return await reader.ReadContentAsync(content, resolved.Path, ct);
    }

    public IReadOnlyList<ConversionRoute> ConversionRoutes => registry.GetConversionRoutes();

    public Task ConvertAsync(
        ConversionRoute route, Stream source, string sourceName, Stream destination, CancellationToken ct = default) =>
        (registry.FindConverter(route) ?? throw new NotSupportedException($"No module converts {route}."))
        .ConvertAsync(route, source, sourceName, destination, ct);
}
