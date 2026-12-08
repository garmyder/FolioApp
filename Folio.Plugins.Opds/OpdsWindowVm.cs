// Folio.Plugins.Opds/OpdsWindowVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.PluginApi;
using Folio.Plugins.Opds.Download;
using Folio.Plugins.Opds.Library;

namespace Folio.Plugins.Opds;

/// <summary>The plugin window: the Catalog and Settings tabs and the link between them.</summary>
public sealed partial class OpdsWindowVm : ObservableObject {
    private const int SettingsTabIndex = 1;

    [ObservableProperty] private int _selectedTabIndex;

    public OpdsWindowVm(ISettingsRegistrationApi settingsApi, BookDownloadService downloads, BookLookup findExistingBooks) {
        Catalog = new OpdsCatalogVm(settingsApi, downloads, findExistingBooks);
        Settings = new OpdsSettingsVm(settingsApi, Catalog.InitializeAsync);
    }

    public OpdsCatalogVm Catalog { get; }

    public OpdsSettingsVm Settings { get; }

    /// <summary>Loads both tabs; with no catalog set up the window opens on the Settings tab.</summary>
    public async Task InitializeAsync() {
        await Settings.LoadAsync();
        await Catalog.InitializeAsync();

        if (Catalog.Servers.Count == 0)
            SelectedTabIndex = SettingsTabIndex;
    }
}
