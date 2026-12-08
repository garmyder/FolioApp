// src/UI/ViewModels/Settings/GeneralSettingsVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Core.Settings;

namespace Folio.UI.ViewModels.Settings;

/// <summary>General settings section — reserved for app-wide options (e.g. UI language).</summary>
public sealed partial class GeneralSettingsVm : ObservableObject, ISettingsSectionVm {
    private readonly AppSettings _settings;

    public string DisplayName => "General";

    public GeneralSettingsVm(AppSettings settings) => _settings = settings;

    /// <inheritdoc/>
    public void Commit() { }
}
