// src/UI/Controls/ConfirmationDialog.xaml.cs

using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Folio.PluginApi;

namespace Folio.UI.Controls;

/// <summary>
/// Lightweight, app-styled replacement for the native MessageBox.
/// Use <see cref="Show"/> for a Yes/No-style confirmation, or
/// <see cref="ShowMessage"/> for a single-button informational/error notice.
/// </summary>
public partial class ConfirmationDialog {
    // Icons are pack:// resources (Build Action = Resource) under src/UI/Assets/Icons/.
    // Cached as static readonly since BitmapImage for a fixed pack URI is immutable and reusable across dialogs.
    private static readonly Dictionary<DialogSeverity, (BitmapImage Icon, Color ConfirmColor)> SeverityStyles = new() {
        [DialogSeverity.Info] = (
            LoadIcon("info.png"), Color.FromRgb(0x15, 0x65, 0xC0)),
        [DialogSeverity.Warning] = (
            LoadIcon("warning.png"), Color.FromRgb(0xF5, 0x7C, 0x00)),
        [DialogSeverity.Danger] = (
            LoadIcon("danger.png"), Color.FromRgb(0xD3, 0x2F, 0x2F)),
        [DialogSeverity.Error] = (
            LoadIcon("error.png"), Color.FromRgb(0xC6, 0x28, 0x28))
    };

    private ConfirmationDialog(
        string title,
        string message,
        string confirmText,
        string? cancelText,
        DialogSeverity severity) {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;

        // No cancel button for single-button notices (cancelText is null)
        if (cancelText is null) {
            CancelButton.Visibility = Visibility.Collapsed;
        }
        else {
            CancelButton.Content = cancelText;
        }

        var (icon, confirmColor) = SeverityStyles[severity];
        IconImage.Source = icon;
        ConfirmButton.Background = new SolidColorBrush(confirmColor);
    }

    /// <summary>Loads a PNG icon embedded as a Resource under src/UI/Assets/Icons/.</summary>
    private static BitmapImage LoadIcon(string fileName) =>
        new(new Uri($"pack://application:,,,/Assets/Icons/{fileName}", UriKind.Absolute));

    private void Confirm_Click(object sender, RoutedEventArgs e) {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) {
        DialogResult = false;
        Close();
    }

    /// <summary>Allows dragging the borderless window by its title area.</summary>
    private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    /// <summary>Closes the dialog as cancelled when Escape is pressed.</summary>
    private void Window_KeyDown(object sender, KeyEventArgs e) {
        if (e.Key == Key.Escape) {
            DialogResult = false;
            Close();
        }
    }

    /// <summary>
    /// Shows a modal Yes/No-style confirmation dialog centered on <paramref name="owner"/>.
    /// Returns <see langword="true"/> only if the user clicked the confirm button.
    /// </summary>
    public static bool Show(
        Window owner,
        string title,
        string message,
        string confirmText = "Yes",
        string cancelText = "Cancel",
        DialogSeverity severity = DialogSeverity.Warning) {
        var dialog = new ConfirmationDialog(title, message, confirmText, cancelText, severity) {
            Owner = owner
        };
        return dialog.ShowDialog() == true;
    }

    /// <summary>
    /// Shows a single-button informational or error notice (no cancel option) centered on <paramref name="owner"/>.
    /// </summary>
    public static void ShowMessage(
        Window owner,
        string title,
        string message,
        string confirmText = "OK",
        DialogSeverity severity = DialogSeverity.Info) {
        var dialog = new ConfirmationDialog(title, message, confirmText, cancelText: null, severity) {
            Owner = owner
        };
        dialog.ShowDialog();
    }
}
