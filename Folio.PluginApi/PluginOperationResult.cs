// Folio.PluginApi/PluginOperationResult.cs

namespace Folio.PluginApi;

/// <summary>
/// Outcome of a single plugin management operation (e.g. changing a plugin’s auto-load flag), returned across
/// the AssemblyLoadContext boundary to the requesting plugin's UI.
/// </summary>
public sealed record PluginOperationResult(bool IsSuccess, string PluginId, string? Error = null) {
    public static PluginOperationResult Success(string pluginId) => new(true, pluginId);
    public static PluginOperationResult Failure(string pluginId, string error) => new(false, pluginId, error);
}
