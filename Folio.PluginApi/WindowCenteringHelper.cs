// Folio.PluginApi/WindowCenteringHelper.cs

using System.Windows;

namespace Folio.PluginApi;

/// <summary>
/// Centers a plugin window over its Owner, correctly handling a maximized owner — WPF's
/// built-in WindowStartupLocation="CenterOwner" uses the owner's restore bounds even while
/// maximized, silently miscentering against its actual full-screen position.
/// </summary>
public static class WindowCenteringHelper {
    /// <summary>
    /// Hooks SourceInitialized to center the window over its Owner before the window is
    /// first shown. Call once from a plugin window's constructor, after InitializeComponent,
    /// with WindowStartupLocation="Manual" set in its XAML.
    /// </summary>
    public static void CenterOverOwnerOnLoad(Window window) {
        window.SourceInitialized += (_, _) => CenterOverOwner(window);
    }

    private static void CenterOverOwner(Window window) {
        if (window.Owner is not { } owner) return;

        double ownerLeft, ownerTop, ownerWidth, ownerHeight;

        if (owner.WindowState == WindowState.Maximized) {
            var workArea = SystemParameters.WorkArea;
            ownerLeft = workArea.Left;
            ownerTop = workArea.Top;
            ownerWidth = workArea.Width;
            ownerHeight = workArea.Height;
        } else {
            ownerLeft = owner.Left;
            ownerTop = owner.Top;
            ownerWidth = owner.ActualWidth;
            ownerHeight = owner.ActualHeight;
        }

        window.Left = ownerLeft + (ownerWidth - window.Width) / 2;
        window.Top = ownerTop + (ownerHeight - window.Height) / 2;
    }
}
