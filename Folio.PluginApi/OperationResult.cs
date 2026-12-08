// Folio.PluginApi/OperationResult.cs

namespace Folio.PluginApi;

/// <summary>
/// Outcome of a host-side operation requested by a plugin.
/// Supports both branch-on-Success and throw-on-failure usage styles.
/// </summary>
public readonly struct OperationResult {
    public bool Success { get; }
    public string? Error { get; }

    private OperationResult(bool success, string? error) {
        Success = success;
        Error = error;
    }

    public static OperationResult Ok() => new(true, null);
    public static OperationResult Fail(string error) => new(false, error);

    /// <summary>Throws PluginOperationException if the operation failed.</summary>
    public void EnsureSuccess() {
        if (!Success)
            throw new PluginOperationException(Error ?? "Operation failed.");
    }
}
