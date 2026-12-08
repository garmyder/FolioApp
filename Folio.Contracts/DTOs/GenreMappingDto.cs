// Folio.Contracts/DTOs/GenreMappingDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>Projection of an unverified genre for the settings editor.</summary>
/// <param name="GenreId">Primary key.</param>
/// <param name="ParentId">The ID of the canonical parent genre, if already mapped; otherwise, null.</param>
/// <param name="Code">Raw code as found in book metadata (e.g. "sf_stimpank").</param>
/// <param name="Translations">Existing translations keyed by language code.</param>
public sealed record GenreMappingDto(
    long GenreId,
    long? ParentId,
    string Code,
    IReadOnlyDictionary<string, string> Translations);
