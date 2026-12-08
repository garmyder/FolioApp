// Folio.Contracts/DTOs/AuthorDeletionInfoDto.cs

namespace Folio.Contracts.DTOs;

public sealed record AuthorDeletionInfoDto(
    int SoleAuthoredBookCount,
    IReadOnlyList<CoAuthorImpactDto> SafeCoAuthors,
    IReadOnlyList<CoAuthorImpactDto> RiskyCoAuthors);

/// <param name="TotalBookCount">Total books by this co-author — helps the user judge the blast radius before opting in.</param>
public sealed record CoAuthorImpactDto(long AuthorId, string Name, int SharedBookCount, int TotalBookCount);
