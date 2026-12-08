// Folio.PluginApi/PluginState.cs

namespace Folio.PluginApi;

/// <summary>
/// Lifecycle state of a plugin as tracked by the host. Distinct from whether the plugin
/// is merely discovered on disk — a plugin only enters this enum once the host has
/// attempted to load and activate it.
/// </summary>
public enum PluginState {
    /// <summary>Discovered on disk but not loaded in this session.</summary>
    NotLoaded,

    /// <summary>Loaded, initialized and enabled — actively contributing to the host.</summary>
    Enabled,

    /// <summary>
    /// A load or activation attempt failed; the instance has been disposed and removed.
    /// </summary>
    Faulted
}
