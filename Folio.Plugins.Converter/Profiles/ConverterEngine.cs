// Folio.Plugins.Converter/Profiles/ConverterEngine.cs

namespace Folio.Plugins.Converter.Profiles;

/// <summary>Defines how a profile is executed.</summary>
public enum ConverterEngine {
    /// <summary>Generic CLI process driven by an argument template.</summary>
    Process,

    /// <summary>The fb2c CLI through the existing dedicated wrapper.</summary>
    Fb2c,

    /// <summary>Conversion performed in-process by the format modules; the routes come from the modules.</summary>
    Native
}
