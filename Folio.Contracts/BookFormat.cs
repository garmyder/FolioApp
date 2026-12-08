// Folio.Contracts/BookFormat.cs

namespace Folio.Contracts;

/// <summary>
/// Closed list of formats for the plugin API only. The host itself identifies formats
/// by FormatId and the module registry; unknown formats surface here as <see cref="Unknown"/>.
/// </summary>
public enum BookFormat {
    Fb2,
    Epub,
    Pdf,
    Mobi,
    Azw,
    Azw3,
    Kfx,
    Kepub,
    Unknown
}

public static class BookFormatExtensions {
    /// <summary>
    /// Converts the BookFormat enum value to a lowercase string representation.
    /// Throws an exception if the format is undefined or invalid.
    /// </summary>
    public static string ToCode(this BookFormat format) {
        // 1. Check if the value is defined in the enum (avoids invalid integer casts like (BookFormat)999)
        // 2. Prevent "Unknown" or default fallback from passing if it's considered an invalid format type
        if (!Enum.IsDefined(format) || format == BookFormat.Unknown) {
            throw new ArgumentOutOfRangeException(nameof(format), format, $"The book format '{format}' is not supported or defined.");
        }

        // Convert enum name (e.g., "Epub", "Pdf") directly to lowercase string ("epub", "pdf")
        return format.ToString().ToLowerInvariant();
    }

    /// <summary>Returns the file extension (with a leading dot) for the format, e.g. ".epub".</summary>
    public static string ToExtension(this BookFormat format) => "." + format.ToCode();

    /// <summary>
    /// Safely parses a string format into a BookFormat enum value.
    /// </summary>
    public static BookFormat FromString(string? formatStr) {
        if (string.IsNullOrWhiteSpace(formatStr))
            return BookFormat.Unknown;

        var cleanStr = formatStr.TrimStart('.');

        return Enum.TryParse<BookFormat>(cleanStr, true, out var result) ? result : BookFormat.Unknown;
    }
}
