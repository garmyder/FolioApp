// Folio.Naming/CharMapTransliterator.cs

namespace Folio.Naming;

/// <summary>
/// Plain letter-by-letter Cyrillic → Latin map, no adherence to any official
/// standard (e.g. Х maps to "X", not the KMU-2010 "Kh"). The base map covers both
/// Ukrainian and Russian alphabets for callers that don't specify a language (e.g.
/// Converter); passing a language code applies overrides for letters whose correct
/// transliteration genuinely differs between the two.
/// </summary>
public sealed class CharMapTransliterator : ITransliterator {
    private static readonly Dictionary<char, string> BaseMap = new() {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g",
        ['д'] = "d", ['е'] = "e", ['ё'] = "yo", ['ж'] = "zh",
        ['з'] = "z", ['и'] = "i", ['й'] = "y", ['к'] = "k",
        ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o",
        ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t",
        ['у'] = "u", ['ф'] = "f", ['х'] = "x", ['ц'] = "ts",
        ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "shch", ['ь'] = "",
        ['ъ'] = "", ['ы'] = "y", ['э'] = "e", ['ю'] = "yu", ['я'] = "ya",
    };

    // Overrides applied only when the book's language is confirmed Ukrainian — everything
    // not listed here stays on BaseMap, shared with the unspecified-language fallback.
    private static readonly Dictionary<char, string> UkrainianOverrides = new() {
        ['г'] = "h", ['ґ'] = "g", ['є'] = "ye", ['і'] = "i", ['и'] = "y",
        ['ї'] = "yi",
    };

    public string Transliterate(string text, string? languageCode = null) {
        var map = GetMapFor(languageCode);
        var result = new System.Text.StringBuilder(text.Length);
        foreach (var c in text)
            result.Append(TransliterateChar(c, map));
        return result.ToString();
    }

    private static IReadOnlyDictionary<char, string> GetMapFor(string? languageCode) {
        if (!string.Equals(languageCode, "uk", StringComparison.OrdinalIgnoreCase))
            return BaseMap;

        var merged = new Dictionary<char, string>(BaseMap);
        foreach (var (key, value) in UkrainianOverrides)
            merged[key] = value;
        return merged;
    }

    private static string TransliterateChar(char c, IReadOnlyDictionary<char, string> map) {
        var isUpper = char.IsUpper(c);
        var lower = char.ToLowerInvariant(c);

        if (!map.TryGetValue(lower, out var mapped))
            return c.ToString();

        if (!isUpper || mapped.Length == 0)
            return mapped;

        return char.ToUpperInvariant(mapped[0]) + mapped[1..];
    }
}
