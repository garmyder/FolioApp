// Folio.Plugins.Converter/Profiles/ConverterProfileMerger.cs

namespace Folio.Plugins.Converter.Profiles;

/// <summary>Merges the preset catalog with the profiles saved by the user.</summary>
public static class ConverterProfileMerger {
    /// <summary>
    /// Catalog-owned fields (name, engine, routes) are refreshed from the presets,
    /// user-owned fields (enabled, path, priority, timeout) are kept, custom profiles are preserved.
    /// </summary>
    public static List<ConverterProfile> Merge(IReadOnlyList<ConverterProfile> presets, IEnumerable<ConverterProfile> saved) {
        var savedList = saved.DistinctBy(p => p.Id).ToList();
        var savedById = savedList.ToDictionary(p => p.Id);
        var presetIds = presets.Select(p => p.Id).ToHashSet();

        var fromCatalog = presets.Select(preset => savedById.TryGetValue(preset.Id, out var user)
            ? preset with {
                Enabled = user.Enabled,
                ExePath = user.ExePath,
                Priority = user.Priority,
                TimeoutSeconds = user.TimeoutSeconds
            }
            : preset);

        return fromCatalog.Concat(savedList.Where(p => !presetIds.Contains(p.Id))).ToList();
    }
}
