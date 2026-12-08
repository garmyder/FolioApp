// Folio.Plugins.Reader/Rendering/ReaderAppearance.cs

namespace Folio.Plugins.Reader.Rendering;

/// <summary>Typography and colors used to render book pages.</summary>
public sealed record ReaderAppearance {
    public string FontFamily { get; init; } = "Georgia, Cambria, Times New Roman";
    public double FontSize { get; init; } = 19;
    public double LineHeightFactor { get; init; } = 1.45;
    public double HorizontalMargin { get; init; } = 28;
    public double TopMargin { get; init; } = 14;
    public double BottomMargin { get; init; } = 22;

    // Colors are hex strings so the appearance can be persisted later without WPF types.
    public string PageBackground { get; init; } = "#FBF8F1";
    public string TextColor { get; init; } = "#2B2B2B";
    public string LinkColor { get; init; } = "#1F5FA8";
}
