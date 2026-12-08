// src/Plugins/StatusBarProgressApi.cs

using Folio.PluginApi;
using Folio.UI.Services;

namespace Folio.Plugins;

internal sealed class StatusBarProgressApi(IStatusBarService statusBar) : IProgressReportingApi {
    public void ReportProgress(string operationLabel, double? percent = null) =>
        System.Windows.Application.Current.Dispatcher.Invoke(() => statusBar.ReportProgress(operationLabel, percent));

    public void Complete(string? finalMessage = null, PluginStatusSeverity severity = PluginStatusSeverity.Success) =>
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
            statusBar.CompleteProgress(finalMessage, MapSeverity(severity)));

    private static StatusSeverity MapSeverity(PluginStatusSeverity severity) => severity switch {
        PluginStatusSeverity.Success => StatusSeverity.Success,
        PluginStatusSeverity.Warning => StatusSeverity.Warning,
        PluginStatusSeverity.Error => StatusSeverity.Error,
        _ => StatusSeverity.Info
    };
}
