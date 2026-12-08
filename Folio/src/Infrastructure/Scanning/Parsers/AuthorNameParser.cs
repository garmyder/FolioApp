// src/Infrastructure/Scanning/Parsers/AuthorNameParser.cs

using Folio.Core.Domain;

namespace Folio.Infrastructure.Scanning.Parsers;

/// <summary>
/// Splits a raw author name string into First/Middle/Last components.
/// Shared by EPUB (dc:creator), MOBI/AZW3 (EXTH 100), and PDF (dc:creator/XMP) parsers,
/// which all receive author names as a single free-form string, which has
/// natively structured &lt;first-name&gt;/&lt;middle-name&gt;/&lt;last-name&gt; elements.
/// </summary>
internal static class AuthorNameParser {
    public static AuthorMetadata Parse(string raw) {
        raw = raw.Trim();
        var parts = raw.Split(',', 2);

        // "Last, First [Middle...]" convention — the given-name part may itself carry
        // a middle name/patronymic (e.g. "Ефремов, Іван Антонович").
        if (parts.Length == 2) {
            var lastName = parts[0].Trim();
            var givenNames = parts[1].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = givenNames.Length > 0 ? givenNames[0] : null;
            var middleName = givenNames.Length > 1 ? string.Join(' ', givenNames[1..]) : null;
            return new AuthorMetadata(firstName, lastName, middleName);
        }

        // No comma — assume "Last First [Middle]" (Ukrainian/Slavic source convention,
        // e.g. "Дашкієв Микола Олександрович"). A wrong guess is a one-off fix via the
        // metadata editor, not a parsing failure — anything else has no confident split.
        var tokens = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return tokens.Length switch {
            2 => new AuthorMetadata(tokens[1], tokens[0], null),
            3 => new AuthorMetadata(tokens[1], tokens[0], tokens[2]),
            _ => new AuthorMetadata(raw, null, null)
        };
    }
}
