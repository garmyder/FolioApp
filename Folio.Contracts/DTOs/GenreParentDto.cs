// Folio.Contracts/DTOs/GenreParentDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>Represents a top-level canonical genre selectable as a parent
/// when verifying an unrecognized genre.</summary>
/// <param name="GenreId">Primary key.</param>
/// <param name="Code">Canonical code (e.g. "sf").</param>
/// <param name="DisplayName">Localized name for the dropdown label.</param>
public sealed record GenreParentDto(long GenreId, string Code, string DisplayName);
