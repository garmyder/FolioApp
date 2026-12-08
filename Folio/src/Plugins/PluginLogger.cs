// src/Plugins/PluginLogger.cs

using Folio.PluginApi;
using Microsoft.Extensions.Logging;

namespace Folio.Plugins;

/// <summary>
/// Adapts the host's Microsoft.Extensions.Logging infrastructure to the
/// minimal IPluginLogger facade exposed to plugins.
/// </summary>
public sealed class PluginLogger(ILogger logger) : IPluginLogger {
    public void Info(string message) => logger.LogInformation("{Message}", message);
    public void Warning(string message) => logger.LogWarning("{Message}", message);
    public void Error(string message, Exception? exception = null) => logger.LogError(exception, "{Message}", message);
}
