// Folio.Infrastructure/Data/Seed/GenreAliasesSeed.cs

namespace Folio.Infrastructure.Data.Seed;

/// <summary>Reference genre data with translations and known aliases.</summary>
internal static class GenreAliasesSeed {
    /// <summary>
    /// Well-known alternative codes that map to canonical genre codes.
    /// These cover common FB2 variants, typos, and hyphenated forms.
    /// </summary>
    public static IReadOnlyList<(string AliasCode, string CanonicalCode)> Aliases => [
        // science fiction variants
        ("science-fiction", "sf"),
        ("science_fiction", "sf"),
        ("sci-fi", "sf"),
        ("scifi", "sf"),

        // fantasy variants
        ("fantasy", "sf_fantasy"),
        ("urban-fantasy", "sf_fantasy_city"),
        ("urban_fantasy", "sf_fantasy_city"),

        // detective variants
        ("det", "detective"),
        ("crime", "det_crime"),
        ("espionage", "det_espionage"),
        ("spy", "det_espionage"),

        // thriller variants
        ("thrill", "thriller"),

        // adventure variants
        ("adv", "adventure"),
        ("western", "adv_western"),

        // children variants
        ("child", "children"),
        ("kids", "children"),
        ("fairy-tale", "child_tale"),
        ("fairy_tale", "child_tale"),

        // prose variants
        ("classic", "prose_classic"),
        ("contemporary", "prose_contemporary"),
        ("historical", "prose_history"),

        // humor variants
        ("satire", "humor_satire"),
        ("anecdote", "humor_anecdote"),

        // nonfiction variants
        ("biography", "nonf_biography"),
        ("publicism", "nonf_publicism"),

        // religion/self-help variants
        ("esoterics", "religion_esoterics"),
        ("self-help", "religion_self"),
        ("self_help", "religion_self"),

        // home variants
        ("cooking", "home_cooking"),
        ("sport", "home_sport"),
        ("health", "home_health"),
        ("diy", "home_diy"),

        // computers variants
        ("programming", "comp_programming"),
        ("databases", "comp_db"),
        ("networking", "comp_osnet"),

        // science variants
        ("history", "sci_history"),
        ("psychology", "sci_psychology"),
        ("philosophy", "sci_philosophy"),
        ("politics", "sci_politics"),
        ("medicine", "sci_medicine"),
        ("math", "sci_math"),
        ("physics", "sci_phys"),
        ("chemistry", "sci_chem"),
        ("biology", "sci_biology"),
    ];
}
