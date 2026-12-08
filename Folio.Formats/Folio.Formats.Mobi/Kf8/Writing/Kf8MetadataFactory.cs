// Folio.Formats.Mobi/Kf8/Writing/Kf8MetadataFactory.cs

using Folio.Formats.Shared.Epub;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Takes the descriptive data of an EPUB package over into the metadata of a KF8 book.</summary>
internal static class Kf8MetadataFactory {
    public const string UnknownAuthor = "Unknown";

    public static Kf8Metadata Create(EpubPackage package, string fallbackTitle) => new() {
        Title = Blank(package.Title) ?? fallbackTitle,
        Authors = package.Authors.Count > 0 ? package.Authors : [UnknownAuthor],
        Language = Blank(package.Language) ?? "en",
        Date = Blank(package.Published),
        Publisher = Blank(package.Publisher),
        Description = Blank(HtmlText.ToPlain(package.Description)),
        Isbn = Blank(package.Isbn),
        Subjects = package.Subjects,
        Contributors = package.Contributors,
        Rights = Blank(package.Rights),
        SeriesName = Blank(package.SeriesName),
        SeriesNumber = Blank(package.SeriesNumber)
    };

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
