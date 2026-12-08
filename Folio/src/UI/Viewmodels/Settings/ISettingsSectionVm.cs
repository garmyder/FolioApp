// src/UI/ViewModels/Settings/ISettingsSectionVm.cs

namespace Folio.UI.ViewModels.Settings;

/// <summary>
/// Contract for a single settings section displayed in the VS-Options-style master list.
/// Each section edits a working copy of its data; <see cref="Commit"/> is called only on OK.
/// </summary>
public interface ISettingsSectionVm {
    /// <summary>Label shown in the left-hand section list.</summary>
    string DisplayName { get; }

    /// <summary>Applies pending edits to the live <see cref="Core.Settings.AppSettings"/> singleton.</summary>
    void Commit();
}
