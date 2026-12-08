// Folio.Plugins.Converter/Extensions/BookFormatExtensions.cs

using Folio.Contracts;
using Folio.Formats.Abstractions;

namespace Folio.Plugins.Converter.Extensions;

public static class BookFormatExtensions {
    /// <summary>Returns the file extension (with dot) used for the given format.</summary>
    public static string GetExtension(this BookFormat format) => format switch {
        BookFormat.Fb2 => ".fb2",
        BookFormat.Epub => ".epub",
        BookFormat.Azw3 => ".azw3",
        BookFormat.Mobi => ".mobi",
        BookFormat.Kfx => ".kfx",
        BookFormat.Kepub => ".kepub",
        _ => throw new NotSupportedException($"Unsupported format: {format}.")
    };

    /// <summary>Maps the plugin API format to the format id of the format modules (the same mapping the host uses).</summary>
    public static FormatId ToFormatId(this BookFormat format) => FormatId.From(format.ToExtension());

    /// <summary>Maps a module format id to the plugin API format; null when the plugin API does not know it.</summary>
    public static BookFormat? ToBookFormat(this FormatId id) =>
        Enum.TryParse<BookFormat>(id.Code, ignoreCase: true, out var format)
        && Enum.IsDefined(format)
        && format != BookFormat.Unknown
            ? format
            : null;
}
