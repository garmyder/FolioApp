// Folio.Infrastructure/Data/Seed/LanguageSeed.cs

namespace Folio.Infrastructure.Data.Seed;

internal static class LanguageSeed {
    public static IReadOnlyList<(string Code, string Name)> Languages => [
        ("uk", "Українська"),
        ("en", "English"),
        ("ru", "Русский")
    ];
}
