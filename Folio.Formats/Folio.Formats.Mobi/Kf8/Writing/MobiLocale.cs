// Folio.Formats.Mobi/Kf8/Writing/MobiLocale.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// The numeric language code of record 0 (the "locale" field). The primary subtag of the language selects it, the region is
/// ignored and unknown languages are English. The values are the ones kindling writes for every ISO 639-1 code.
/// </summary>
internal static class MobiLocale {
    public const int English = 9;

    private static readonly Dictionary<string, int> Codes = new(StringComparer.OrdinalIgnoreCase) {
        ["af"] = 0x36, ["ar"] = 0x1, ["ba"] = 0x6D, ["be"] = 0x23, ["bg"] = 0x2, ["ca"] = 0x3, ["cs"] = 0x5,
        ["cy"] = 0x52, ["da"] = 0x6, ["de"] = 0x7, ["el"] = 0x8, ["es"] = 0xA, ["et"] = 0x25, ["eu"] = 0x2D,
        ["fa"] = 0x29, ["fi"] = 0xB, ["fo"] = 0x38, ["fr"] = 0x40C, ["ga"] = 0x3C, ["gl"] = 0x56, ["he"] = 0xD,
        ["hr"] = 0x1A, ["hu"] = 0xE, ["id"] = 0x21, ["is"] = 0xF, ["it"] = 0x10, ["ja"] = 0x11, ["kk"] = 0x3F,
        ["ko"] = 0x412, ["ky"] = 0x40, ["lb"] = 0x6E, ["lt"] = 0x27, ["lv"] = 0x26, ["mi"] = 0x81, ["mk"] = 0x2F,
        ["mn"] = 0x50, ["ms"] = 0x3E, ["mt"] = 0x3A, ["nb"] = 0x14, ["nl"] = 0x13, ["nn"] = 0x14, ["no"] = 0x14,
        ["oc"] = 0x82, ["pl"] = 0x15, ["ps"] = 0x63, ["pt"] = 0x16, ["ro"] = 0x18, ["ru"] = 0x19, ["sd"] = 0x59,
        ["sk"] = 0x1B, ["sl"] = 0x24, ["sq"] = 0x1C, ["sr"] = 0x1A, ["sv"] = 0x1D, ["sw"] = 0x41, ["tg"] = 0x28,
        ["th"] = 0x1E, ["tr"] = 0x1F, ["tt"] = 0x44, ["ug"] = 0x80, ["uk"] = 0x22, ["ur"] = 0x20, ["vi"] = 0x2A,
        ["zh"] = 0x4,
    };

    public static int Of(string language) {
        var primary = language.Replace('_', '-').Split('-')[0];
        return Codes.GetValueOrDefault(primary, English);
    }
}
