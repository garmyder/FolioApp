// src/UI/ViewModels/Settings/IApplyable.cs

using System.ComponentModel;

namespace Folio.UI.ViewModels.Settings;

/// <summary>Opt-in contract for settings sections that support mid-session persistence
/// via an Apply button, without closing the window.</summary>
public interface IApplyable : INotifyPropertyChanged {
    /// <summary>Whether this section has pending changes not yet persisted.</summary>
    bool IsDirty { get; }

    /// <summary>Persists pending changes and refreshes the section's state.</summary>
    Task ApplyAsync(CancellationToken ct = default);
}
