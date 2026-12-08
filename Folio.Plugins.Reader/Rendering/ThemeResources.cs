// Folio.Plugins.Reader/Rendering/ThemeResources.cs

using System.Windows;
using System.Windows.Media;

namespace Folio.Plugins.Reader.Rendering;

/// <summary>Publishes the brushes of a theme as window resources consumed through DynamicResource.</summary>
internal static class ThemeResources {
    public static void Apply(ResourceDictionary resources, ReaderTheme theme) {
        var page = (Color)ColorConverter.ConvertFromString(theme.PageBackground);
        var text = (Color)ColorConverter.ConvertFromString(theme.TextColor);

        resources["PageBrush"] = Solid(page);

        // Interface colors are the text color at different opacities, so any theme stays consistent.
        resources["IconBrush"] = Solid(text, 0.60);
        resources["IconHoverFrameBrush"] = Solid(text, 0.25);
        resources["IconHoverFillBrush"] = Solid(text, 0.08);
        resources["IconPressedFillBrush"] = Solid(text, 0.16);

        resources["StripBrush"] = Solid(text, 0.18);
        resources["StripHoverBrush"] = Solid(text, 0.55);
        resources["StripHoverFillBrush"] = Solid(text, 0.04);

        resources["ProgressTrackBrush"] = Solid(text, 0.08);
        resources["ProgressBarBrush"] = Solid(ProgressColor);

        resources["PageNumberBrush"] = Solid(text, 0.45);

        resources["WindowBorderBrush"] = Solid(text, 0.25);

        resources["PopupBackBrush"] = Solid(page);
        resources["PopupBorderBrush"] = Solid(text, 0.25);
        resources["PopupTextBrush"] = Solid(text, 0.90);
        resources["PopupHoverBrush"] = Solid(text, 0.07);
        resources["PopupSelectedBrush"] = Solid(text, 0.14);
    }

    private static SolidColorBrush Solid(Color color, double opacity = 1) {
        var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * opacity), color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    // Fixed accent: the progress line must stay clearly visible on every theme.
    private static readonly Color ProgressColor = Color.FromRgb(0xE5, 0x39, 0x35);
}
