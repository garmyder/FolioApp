// Folio.PluginApi/IPluginLogger.cs

namespace Folio.PluginApi;

/// <summary>
/// Minimal logging facade so plugins don't need a direct dependency
/// on Microsoft.Extensions.Logging or any host-specific logging implementation.
/// </summary>
public interface IPluginLogger {
    void Info(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}
