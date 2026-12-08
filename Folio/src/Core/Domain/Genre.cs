// Folio.Core/Domain/Genre.cs

using Folio.Contracts;

namespace Folio.Core.Domain;

public sealed class Genre {
    public long GenreId { get; private set; }
    public string Code { get; private set; } = null!;
    public long? ParentId { get; private set; }

    /// <summary>Trust/origin state — see <see cref="GenreStatus"/>.</summary>
    public GenreStatus Status { get; private set; }

    // Navigation
    public Genre? Parent { get; private set; }
    public ICollection<Genre> SubGenres { get; private set; } = [];
    public ICollection<GenreTranslation> Translations { get; private set; } = [];
    public ICollection<GenreAlias> Aliases { get; private set; } = [];
    public ICollection<Book> Books { get; private set; } = [];

    /// <summary>Required by EF Core.</summary>
    private Genre() {
    }

    /// <summary>Creates a system (seeded) genre — verified by default.</summary>
    public Genre(string code, long? parentId = null) {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        ParentId = parentId;
        Status = GenreStatus.System;
    }

    /// <summary>Creates a genre already confirmed by the user (restored from the shared extensions file).</summary>
    public static Genre CreateVerified(string code, long? parentId) => new() {
        Code = code,
        ParentId = parentId,
        Status = GenreStatus.Verified,
    };

    /// <summary>Creates an unverified genre discovered during import.</summary>
    public static Genre CreateUnverified(string code) => new() {
        Code = code,
        Status = GenreStatus.Unverified,
    };

    /// <summary>
    /// Confirms a genre restored from the user's extensions file. Unlike <see cref="Verify"/> it also
    /// accepts System: libraries seeded by an older version created such genres with that status.
    /// </summary>
    public void RestoreAsVerified() {
        if (Status is GenreStatus.Unverified or GenreStatus.System)
            Status = GenreStatus.Verified;
    }

    /// <summary>Marks the genre as confirmed by the user.</summary>
    public void Verify() {
        if (Status == GenreStatus.Unverified)
            Status = GenreStatus.Verified;
    }

    /// <summary>
    /// Marks this genre as superseded by an alias pointing to another canonical genre.
    /// Allowed from Unverified (normal flow) or Verified (self-repair path for a genre that
    /// was mistakenly promoted — e.g. via a partially-filled row applied during testing —
    /// and should now be corrected to an alias instead). The row and its id are preserved;
    /// already-imported books keep referencing it as a valid Genre.
    /// </summary>
    public void MarkAsAliased() {
        if (Status is GenreStatus.Unverified or GenreStatus.Verified)
            Status = GenreStatus.Aliased;
    }

    /// <summary>Returns localized name, falling back to English, then to code.</summary>
    public string GetName(string languageCode) =>
        Translations.FirstOrDefault(t => t.LanguageCode == languageCode)?.Name
        ?? Translations.FirstOrDefault(t => t.LanguageCode == "en")?.Name
        ?? Code;

    /// <summary>Assigns a canonical parent genre during verification.</summary>
    public void SetParent(long parentId) => ParentId = parentId;
}
