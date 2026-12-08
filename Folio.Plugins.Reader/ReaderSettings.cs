// Folio.Plugins.Reader/ReaderSettings.cs

using Folio.Plugins.Reader.Rendering;

namespace Folio.Plugins.Reader;

/// <summary>Persisted reader preferences: typography, theme and window placement.</summary>
public sealed class ReaderSettings {
    public string FontFamily { get; set; } = "Georgia";
    public double FontSize { get; set; } = 19;
    public double LineHeightFactor { get; set; } = 1.5;
    public double HorizontalMargin { get; set; } = 28;
    public string ThemeId { get; set; } = ReaderTheme.DefaultId;

    // Window placement stays null until the window has been shown at least once.
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double? WindowWidth { get; set; }
    public double? WindowHeight { get; set; }

    private const int MaxPositions = 200;

    // The dictionary is copied: snapshots are serialized while the window keeps updating its own instance.
    public ReaderSettings Clone() {
        var copy = (ReaderSettings)MemberwiseClone();
        copy.Positions = new Dictionary<string, ReadingPosition>(Positions);
        return copy;
    }

    /// <summary>Reading positions by book key; the least recently updated ones are dropped over <see cref="MaxPositions"/>.</summary>
    public Dictionary<string, ReadingPosition> Positions { get; set; } = [];

    public ReadingPosition? FindPosition(string key) => Positions.GetValueOrDefault(key);

    /// <summary>Stores the position; returns false (and changes nothing) when it equals the stored one.</summary>
    public bool RememberPosition(string key, int chapter, double fraction) {
        if (Positions.TryGetValue(key, out var current) &&
            current.Chapter == chapter && Math.Abs(current.Fraction - fraction) < 1e-6)
            return false;

        Positions[key] = new ReadingPosition { Chapter = chapter, Fraction = fraction, UpdatedUtc = DateTime.UtcNow };

        var stale = Positions.OrderBy(p => p.Value.UpdatedUtc).Take(Positions.Count - MaxPositions).Select(p => p.Key).ToList();
        foreach (var staleKey in stale) Positions.Remove(staleKey);

        return true;
    }
}
