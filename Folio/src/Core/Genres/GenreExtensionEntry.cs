// Folio.Core/Genres/GenreExtensionEntry.cs

namespace Folio.Core.Genres;

/// <summary>
/// A single user-confirmed genre mapping to be persisted across all libraries:
/// its canonical code, parent genre code, and translated names.
/// </summary>
public sealed record GenreExtensionEntry(
    string Code,
    string? ParentCode,
    IReadOnlyDictionary<string, string> Translations);
