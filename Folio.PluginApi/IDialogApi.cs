// Folio.PluginApi/IDialogApi.cs

using System.Windows;

namespace Folio.PluginApi;

/// <summary>
/// The host's styled dialogs, so plugin dialogs look the same as the application's own.
/// All methods are modal and must be called on the UI thread.
/// </summary>
public interface IDialogApi {
    /// <summary>
    /// Shows a modal confirmation dialog centered on <paramref name="owner"/>.
    /// Returns <see langword="true"/> only if the user clicked the confirm button.
    /// </summary>
    bool Confirm(
        Window owner,
        string title,
        string message,
        string confirmText = "Yes",
        string cancelText = "Cancel",
        DialogSeverity severity = DialogSeverity.Warning);

    /// <summary>
    /// Shows a single-button informational or error notice centered on <paramref name="owner"/>.
    /// </summary>
    void ShowMessage(
        Window owner,
        string title,
        string message,
        string confirmText = "OK",
        DialogSeverity severity = DialogSeverity.Info);
}
