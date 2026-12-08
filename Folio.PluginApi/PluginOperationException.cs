// Folio.PluginApi/PluginOperationException.cs

namespace Folio.PluginApi;

/// <summary>
/// Thrown by OperationResult.EnsureSuccess() when a host-side operation fails.
/// </summary>
public sealed class PluginOperationException(string message) : Exception(message);