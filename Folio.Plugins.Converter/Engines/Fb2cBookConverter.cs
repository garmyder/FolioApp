// Folio.Plugins.Converter/Engines/Fb2cBookConverter.cs

using Folio.Contracts;
using Folio.Plugins.Converter.Abstractions;
using Folio.Plugins.Converter.Profiles;

namespace Folio.Plugins.Converter.Engines;

/// <summary>Adapts the existing fb2c CLI wrappers to the generic converter contract.</summary>
public sealed class Fb2cBookConverter : IBookConverter {
    private readonly ConverterProfile _profile;
    private readonly Dictionary<BookFormat, IFb2Converter> _inner;

    public Fb2cBookConverter(ConverterProfile profile) {
        _profile = profile;
        Routes = profile.ToConversionRoutes();

        // One wrapper per target format; the fb2c format name matches the enum name.
        _inner = profile.Routes
            .Where(r => r.From == BookFormat.Fb2)
            .ToDictionary(
                r => r.To,
                r => (IFb2Converter)new Fb2ConverterCliConverter(
                    profile.ExePath,
                    r.To.ToCode(),
                    r.To.ToCode().ToUpperInvariant(),
                    r.To.ToExtension()));
    }

    public string Id => _profile.Id;
    public string DisplayName => _profile.DisplayName;
    public int Priority => _profile.Priority;
    public bool IsAvailable => _profile.Enabled && _inner.Values.Any(c => c.IsAvailable);
    public IReadOnlyList<ConversionRoute> Routes { get; }

    public Task ConvertAsync(ConversionRoute route, string sourcePath, string destinationPath, CancellationToken ct = default) =>
        _inner[route.To].ConvertAsync(sourcePath, destinationPath);
}
