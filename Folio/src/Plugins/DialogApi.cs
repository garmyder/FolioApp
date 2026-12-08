// src/Plugins/DialogApi.cs

using System.Windows;
using Folio.PluginApi;
using Folio.UI.Controls;

namespace Folio.Plugins;

/// <summary>
/// Plugin-facing facade over the application's <see cref="ConfirmationDialog"/>.
/// Adds no logic of its own, so plugin dialogs stay identical to the host's.
/// </summary>
public sealed class DialogApi : IDialogApi {
    public bool Confirm(Window owner, string title, string message, string confirmText, string cancelText, DialogSeverity severity) =>
        ConfirmationDialog.Show(owner, title, message, confirmText, cancelText, severity);

    public void ShowMessage(Window owner, string title, string message, string confirmText, DialogSeverity severity) =>
        ConfirmationDialog.ShowMessage(owner, title, message, confirmText, severity);
}
