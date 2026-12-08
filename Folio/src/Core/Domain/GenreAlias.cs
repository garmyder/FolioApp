// Folio.Core/Domain/GenreAlias.cs

namespace Folio.Core.Domain;

/// <summary>
/// Maps alternative or misspelled genre codes (e.g. "sci-fi", "science-fiction")
/// to a canonical <see cref="Genre"/>.
/// </summary>
public sealed class GenreAlias {
    /// <summary>The alternative code as it appears in source files (e.g. FB2).</summary>
    public string AliasCode { get; private set; } = null!;

    public long GenreId { get; private set; }

    // Navigation
    public Genre Genre { get; private set; } = null!;

    /// <summary>Required by EF Core.</summary>
    private GenreAlias() {
    }

    public GenreAlias(string aliasCode, long genreId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(aliasCode);
        AliasCode = aliasCode;
        GenreId = genreId;
    }

    /// <summary>Creates an alias via navigation — use when GenreId is not yet known (new unsaved Genre).</summary>
    public static GenreAlias For(string aliasCode, Genre genre) => new() {
        AliasCode = aliasCode,
        Genre = genre,
    };
}
