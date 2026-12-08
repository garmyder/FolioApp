// src/UI/About/PluginsSection.cs

using Folio.PluginApi;

namespace Folio.UI.About;

/// <summary>Plugins known to the host with their versions and states (Enabled, NotLoaded, Faulted).</summary>
public sealed class PluginsSection(IPluginManagementApi pluginApi) : IAboutSection {
    public string Title => "Plugins";

    public ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default) {
        var entries = pluginApi.GetAvailablePlugins()
            .OrderBy(p => p.Name)
            .Select(p => new AboutEntry(p.Name, $"{p.Version} ({p.State})"))
            .ToList();

        return ValueTask.FromResult<IReadOnlyList<AboutEntry>>(
            entries.Count > 0 ? entries : [new("Plugins", "None found")]);
    }
}
