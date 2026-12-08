// Folio.PluginApi/PluginInfo.cs

namespace Folio.PluginApi;

/// <summary>
/// Read-only snapshot of a single plugin's identity and lifecycle state, safe to pass
/// across the AssemblyLoadContext boundary (plain data, no host-side types).
/// IsAutoLoadEnabled is independent of State: a plugin can be Enabled right now yet
/// flagged to skip loading on the next startup, or NotLoaded now yet still eligible
/// to auto-load next time.
/// </summary>
public sealed record PluginInfo(string Id, string Name, Version Version, PluginState State, bool IsAutoLoadEnabled);
