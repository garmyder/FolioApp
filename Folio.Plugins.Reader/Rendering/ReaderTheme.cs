// Folio.Plugins.Reader/Rendering/ReaderTheme.cs

namespace Folio.Plugins.Reader.Rendering;

/// <summary>A color scheme of the reader; all other interface colors are derived from these three.</summary>
public sealed record ReaderTheme(string Id, string Name, string PageBackground, string TextColor, string LinkColor) {
    public const string DefaultId = "paper";

    public static IReadOnlyList<ReaderTheme> All { get; } = [
        new(DefaultId, "Paper", "#FBF8F1", "#2B2B2B", "#1F5FA8"),
        new("sepia", "Sepia", "#F1E4C7", "#4B3621", "#8A4B08"),
        new("dark", "Dark", "#1E1E1E", "#CFCFCF", "#7FB2E5")
    ];

    public static ReaderTheme Find(string? id) => All.FirstOrDefault(t => t.Id == id) ?? All[0];
}
