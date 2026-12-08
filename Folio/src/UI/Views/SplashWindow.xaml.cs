// src/UI/Views/SplashWindow.xaml.cs

using System.Windows;

namespace Folio.UI.Views;

/// <summary>
/// Lightweight, DI-free startup splash shown for the duration of database migration
/// and plugin loading. Created and owned entirely by App.OnStartup — never resolved
/// from the DI container, since it must be shown before the container even exists.
/// </summary>
public partial class SplashWindow : Window {
    public SplashWindow() => InitializeComponent();

    /// <summary>Updates the status line shown under the progress bar.</summary>
    public void SetStatus(string message) => StatusText.Text = message;
}
