// Folio.Contracts/DTOs/GenreRefDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>Genre attached to a book: stable code for filtering plus the localized display name.</summary>
public sealed record GenreRefDto(string Code, string Name);
