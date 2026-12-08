// Folio.Plugins.Converter/Engines/NativeBookConverter.cs

using System.IO;
using Folio.PluginApi;
using Folio.Plugins.Converter.Abstractions;
using Folio.Plugins.Converter.Extensions;
using Folio.Plugins.Converter.Profiles;
using ModuleRoute = Folio.Formats.Abstractions.ConversionRoute;

namespace Folio.Plugins.Converter.Engines;

/// <summary>Converter that runs inside the application: the format modules do the work, no external program is involved.</summary>
public sealed class NativeBookConverter(ConverterProfile profile, IFormatApi formats) : IBookConverter {
    public string Id => profile.Id;
    public string DisplayName => profile.DisplayName;
    public int Priority => profile.Priority;
    public bool IsAvailable => profile.Enabled && Routes.Count > 0;
    public IReadOnlyList<ConversionRoute> Routes { get; } = profile.ToConversionRoutes();

    public async Task ConvertAsync(ConversionRoute route, string sourcePath, string destinationPath, CancellationToken ct = default) {
        await using var source = new FileStream(
            sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81_920, useAsync: true);
        await using var destination = new FileStream(
            destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81_920, useAsync: true);

        await formats.ConvertAsync(
            new ModuleRoute(route.From.ToFormatId(), route.To.ToFormatId()),
            source,
            Path.GetFileName(sourcePath),
            destination,
            ct);
    }
}
