// Folio.PluginApi/IProgressReportingApi.cs

namespace Folio.PluginApi;

/// <summary>
/// Lets a plugin report progress on a long-running operation via the host's
/// shared status bar.
/// </summary>
public interface IProgressReportingApi {
    /// <summary>Starts/updates a busy state. Omit percent for an indeterminate progress bar.</summary>
    void ReportProgress(string operationLabel, double? percent = null);

    /// <summary>Ends the busy state with a final message.</summary>
    void Complete(string? finalMessage = null, PluginStatusSeverity severity = PluginStatusSeverity.Success);
}

/// <summary>Mirrors the host's status severity without exposing the host's UI-layer enum to plugins.</summary>
public enum PluginStatusSeverity {
    Info,
    Success,
    Warning,
    Error
}
