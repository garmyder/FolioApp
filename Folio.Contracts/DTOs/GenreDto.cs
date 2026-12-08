// Folio.Contracts/DTOs/GenreDto.cs

namespace Folio.Contracts.DTOs;

public sealed record GenreDto(
    long GenreId,
    string Code,
    string DisplayName,
    long? ParentId,
    GenreStatus Status,
    int BookCount);
