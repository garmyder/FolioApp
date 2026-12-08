// src/UI/ViewModels/Settings/IAsyncLoadable.cs

namespace Folio.UI.ViewModels.Settings;

/// <summary>Opt-in contract for settings sections that load data asynchronously
/// when they become the active section.</summary>
public interface IAsyncLoadable {
    /// <summary>Loads or refreshes the section's data from the database.</summary>
    Task LoadAsync(CancellationToken ct = default);
}
