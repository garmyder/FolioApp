// Folio.Core/Domain/GenreTranslation.cs

namespace Folio.Core.Domain;

public sealed class GenreTranslation {
    public long GenreId { get; private set; }
    public string LanguageCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    // Navigation
    public Genre Genre { get; private set; } = null!;

    /// <summary>Required by EF Core.</summary>
    private GenreTranslation() {
    }

    /// <summary>Creates a translation for an already-persisted genre (GenreId is known).</summary>
    public GenreTranslation(long genreId, string languageCode, string name) {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        GenreId = genreId;
        LanguageCode = languageCode;
        Name = name;
    }

    /// <summary>
    /// Creates a stub translation for a newly created (unsaved) genre.
    /// Uses the navigation property so EF resolves the FK on SaveChangesAsync.
    /// </summary>
    public static GenreTranslation CreateForNewGenre(
        Genre genre, string languageCode, string placeholderName) => new() {
        Genre = genre,
        LanguageCode = languageCode,
        Name = placeholderName,
    };

    /// <summary>Updates the display name (used in the Unverified Genres UI).</summary>
    public void UpdateName(string name) {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }
}
