// Folio.Core/Genres/GenreAliasEntry.cs

namespace Folio.Core.Genres;

/// <summary>An alternative code mapped to an existing canonical genre code, stored alongside user-confirmed genre extensions.</summary>
public sealed record GenreAliasEntry(string AliasCode, string CanonicalCode);
