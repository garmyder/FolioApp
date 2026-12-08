// Folio.Formats.Abstractions/FormatId.cs

namespace Folio.Formats.Abstractions;

/// <summary>Stable lowercase code of a book format (e.g. "fb2", "azw3"); stored in the database as plain text.</summary>
public readonly record struct FormatId(string Code) {
    /// <summary>Creates an id from user-facing text: ".AZW3" and "azw3" are the same format.</summary>
    public static FormatId From(string code) {
        var normalized = code.Trim().TrimStart('.').ToLowerInvariant();
        if (normalized.Length == 0)
            throw new ArgumentException("A format code cannot be empty.", nameof(code));

        return new FormatId(normalized);
    }

    public override string ToString() => Code;
}
