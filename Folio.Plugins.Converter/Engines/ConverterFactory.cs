// Folio.Plugins.Converter/Engines/ConverterFactory.cs

using Folio.PluginApi;
using Folio.Plugins.Converter.Abstractions;
using Folio.Plugins.Converter.Profiles;

namespace Folio.Plugins.Converter.Engines;

/// <summary>Creates a converter instance for a profile according to its engine.</summary>
public static class ConverterFactory {
    public static IBookConverter Create(ConverterProfile profile, IFormatApi formats) => profile.Engine switch {
        ConverterEngine.Process => new ProcessBookConverter(profile),
        ConverterEngine.Fb2c => new Fb2cBookConverter(profile),
        ConverterEngine.Native => new NativeBookConverter(profile, formats),
        _ => throw new NotSupportedException($"Unsupported converter engine: {profile.Engine}.")
    };
}
