// src/Application/Books/Queries/GetFilterOptions/GetFilterOptionsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Books.Queries.GetFilterOptions;

/// <param name="AuthorIds">Authors that limit the counters; <c>null</c> means the whole library.</param>
public sealed record GetFilterOptionsQuery(IReadOnlyList<long>? AuthorIds = null)
    : IRequest<FilterOptionsDto>;

public sealed record FilterOptionsDto(
    IReadOnlyList<LanguageDto> Languages,
    IReadOnlyList<GenreDto> Genres,
    ReadingCountersDto ReadingCounters,
    RatingCountersDto RatingCounters);

public sealed record ReadingCountersDto(int ReadCount, int UnreadCount);

public sealed record RatingCountersDto(
    int PoorCount,
    int BlandCount,
    int ReadableCount,
    int InterestingCount,
    int ExcellentCount,
    int UnratedCount);
