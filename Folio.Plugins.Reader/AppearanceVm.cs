// Folio.Plugins.Reader/AppearanceVm.cs

using System.ComponentModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Plugins.Reader.Rendering;

namespace Folio.Plugins.Reader;

/// <summary>Editable typography and theme state shared by every book opened in the reader window.</summary>
public sealed partial class AppearanceVm : ObservableObject {
    private const double MinFontSize = 12, MaxFontSize = 36;
    private const double MinLineHeight = 1.1, MaxLineHeight = 2.0;
    private const double MinMargin = 8, MaxMargin = 120, MarginStep = 8;

    // Readable families offered to the user; only the ones installed on this machine are shown.
    private static readonly string[] CandidateFonts = [
        "Georgia", "Cambria", "Constantia", "Palatino Linotype", "Book Antiqua", "Times New Roman",
        "Garamond", "Segoe UI", "Calibri", "Verdana", "Arial", "Tahoma"
    ];

    [ObservableProperty] private string _fontFamily;
    [ObservableProperty] private double _fontSize;
    [ObservableProperty] private double _lineHeightFactor;
    [ObservableProperty] private double _horizontalMargin;
    [ObservableProperty] private ReaderTheme _theme;

    public AppearanceVm(ReaderSettings settings) {
        _fontFamily = settings.FontFamily;
        _fontSize = settings.FontSize;
        _lineHeightFactor = settings.LineHeightFactor;
        _horizontalMargin = settings.HorizontalMargin;
        _theme = ReaderTheme.Find(settings.ThemeId);

        AvailableFonts = BuildFontList(settings.FontFamily);
    }

    public IReadOnlyList<string> AvailableFonts { get; }
    public IReadOnlyList<ReaderTheme> Themes => ReaderTheme.All;

    /// <summary>Raised after any appearance property changed, so the page can be re-rendered.</summary>
    public event Action? Changed;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e) {
        base.OnPropertyChanged(e);

        if (e.PropertyName is nameof(FontFamily) or nameof(FontSize) or nameof(LineHeightFactor)
            or nameof(HorizontalMargin) or nameof(Theme))
            Changed?.Invoke();
    }

    [RelayCommand]
    private void IncreaseFontSize() => FontSize = Math.Min(MaxFontSize, FontSize + 1);

    [RelayCommand]
    private void DecreaseFontSize() => FontSize = Math.Max(MinFontSize, FontSize - 1);

    [RelayCommand]
    private void IncreaseLineHeight() => LineHeightFactor = Math.Min(MaxLineHeight, Math.Round(LineHeightFactor + 0.1, 1));

    [RelayCommand]
    private void DecreaseLineHeight() => LineHeightFactor = Math.Max(MinLineHeight, Math.Round(LineHeightFactor - 0.1, 1));

    [RelayCommand]
    private void IncreaseMargin() => HorizontalMargin = Math.Min(MaxMargin, HorizontalMargin + MarginStep);

    [RelayCommand]
    private void DecreaseMargin() => HorizontalMargin = Math.Max(MinMargin, HorizontalMargin - MarginStep);

    /// <summary>Builds the rendering description; the chosen family is followed by fallbacks for missing glyphs.</summary>
    public ReaderAppearance ToAppearance() => new() {
        FontFamily = $"{FontFamily}, Georgia, Times New Roman",
        FontSize = FontSize,
        LineHeightFactor = LineHeightFactor,
        HorizontalMargin = HorizontalMargin,
        PageBackground = Theme.PageBackground,
        TextColor = Theme.TextColor,
        LinkColor = Theme.LinkColor
    };

    public void WriteTo(ReaderSettings settings) {
        settings.FontFamily = FontFamily;
        settings.FontSize = FontSize;
        settings.LineHeightFactor = LineHeightFactor;
        settings.HorizontalMargin = HorizontalMargin;
        settings.ThemeId = Theme.Id;
    }

    private static IReadOnlyList<string> BuildFontList(string current) {
        var installed = Fonts.SystemFontFamilies.Select(f => f.Source).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fonts = CandidateFonts.Where(installed.Contains).ToList();

        // A previously saved font must stay selectable even when it is not among the candidates.
        if (!fonts.Contains(current, StringComparer.OrdinalIgnoreCase))
            fonts.Insert(0, current);

        return fonts;
    }
}
