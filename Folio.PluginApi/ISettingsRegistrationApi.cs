// Folio.PluginApi/ISettingsRegistrationApi.cs

namespace Folio.PluginApi;

/// <summary>
/// Typed persistence for a plugin's own settings, stored per-plugin on disk.
/// Serialization happens host-side, so the settings type only needs to be
/// a plain POCO — no shared-assembly requirement across the ALC boundary.
/// </summary>
public interface ISettingsRegistrationApi {
    Task<T?> LoadAsync<T>(CancellationToken ct = default) where T : class;
    Task SaveAsync<T>(T settings, CancellationToken ct = default) where T : class;
}
