// Folio.Plugins.Converter/ConverterSettings.cs

using Folio.Plugins.Converter.Profiles;

namespace Folio.Plugins.Converter;

public sealed class ConverterSettings {
    public List<ConverterProfile> Profiles { get; set; } = [];

    public string OutputRootDirectory { get; set; } = string.Empty;
    public string PathTemplate { get; set; } = "{AuthorName}\\{Title}";

    /// <summary>Template for books with several authors; {AuthorName} lists all of them.</summary>
    public string MultiAuthorPathTemplate { get; set; } = "{AuthorName}\\{Title}";

    public bool TransliterateFolderNames { get; set; }

    /// <summary>Merges the preset catalog into the saved profiles and migrates legacy values; safe to call repeatedly.</summary>
    public void ApplyPresets(IReadOnlyList<ConverterProfile> presets) {
        Profiles = ConverterProfileMerger.Merge(presets, Profiles);
    }
}
