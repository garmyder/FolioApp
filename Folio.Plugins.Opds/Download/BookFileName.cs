// Folio.Plugins.Opds/Download/BookFileName.cs

using System.Text.RegularExpressions;
using Folio.Plugins.Opds.Feed;

namespace Folio.Plugins.Opds.Download;

/// <summary>Builds the name under which a downloaded book is saved.</summary>
internal static partial class BookFileName {
    private const int MaxLength = 120;
    private const string InvalidChars = "<>:\"/\\|?*";

    /// <summary>"Authors - Title" without extension, safe as a Windows file name.</summary>
    public static string Build(OpdsEntry entry) {
        var title = entry.Title.Trim();
        var name = entry.Authors.Count > 0 ? $"{string.Join(", ", entry.Authors)} - {title}" : title;

        var cleaned = new string(name.Select(c => char.IsControl(c) || InvalidChars.Contains(c) ? ' ' : c).ToArray());
        cleaned = Spaces().Replace(cleaned, " ").Trim();

        if (cleaned.Length > MaxLength) {
            cleaned = cleaned[..MaxLength];

            // Never cut a surrogate pair in half.
            if (char.IsHighSurrogate(cleaned[^1]))
                cleaned = cleaned[..^1];
        }

        cleaned = cleaned.TrimEnd('.', ' ');
        return cleaned.Length > 0 ? cleaned : "book";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
