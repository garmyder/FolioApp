// Folio.Formats.Mobi/MetadataBuilder.cs

using Folio.Formats.Mobi.Container;
using Folio.Formats.Mobi.Resources;

namespace Folio.Formats.Mobi;

/// <summary>Assembles <see cref="MobiMetadata"/> from the header, the EXTH block and the cover record.</summary>
internal static class MetadataBuilder {
    public static MobiMetadata Build(MobiFile file) {
        var header = file.Header;
        var exth = header.Exth;

        // The full name goes first: EXTH 503 (updated title) is often absent in converter-generated files.
        var title = header.Title ?? exth.First(ExthTag.UpdatedTitle) ?? file.Database.Name;

        return new MobiMetadata(
            title.Trim(),
            exth.All(ExthTag.Author),
            exth.First(ExthTag.Publisher),
            exth.First(ExthTag.Description),
            exth.First(ExthTag.Isbn),
            exth.First(ExthTag.Published),
            exth.First(ExthTag.Rights),
            exth.First(ExthTag.Language) ?? LocaleName(header.Locale),
            exth.All(ExthTag.Subject).Distinct().ToList(),
            exth.First(ExthTag.Asin),
            exth.First(ExthTag.SeriesName),
            exth.First(ExthTag.SeriesNumber),
            ResourceLoader.FindCover(file.Database, header));
    }

    // Only the low byte of the locale identifies the language; the high byte is a regional dialect.
    private static string? LocaleName(int locale) =>
        locale == 0
            ? null
            : (locale & 0xFF) switch {
                0x01 => "ar", 0x02 => "bg", 0x03 => "ca", 0x04 => "zh", 0x05 => "cs", 0x06 => "da",
                0x07 => "de", 0x08 => "el", 0x09 => "en", 0x0A => "es", 0x0B => "fi", 0x0C => "fr",
                0x0D => "he", 0x0E => "hu", 0x0F => "is", 0x10 => "it", 0x11 => "ja", 0x12 => "ko",
                0x13 => "nl", 0x14 => "no", 0x15 => "pl", 0x16 => "pt", 0x18 => "ro", 0x19 => "ru",
                0x1A => "hr", 0x1B => "sk", 0x1D => "sv", 0x1E => "th", 0x1F => "tr", 0x22 => "uk",
                _ => null
            };
}
