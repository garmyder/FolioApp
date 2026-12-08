// src/Application/Genres/Queries/GetUnverifiedGenres/GetGenreMappingsQuery.cs

using Folio.Contracts;
using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Genres.Queries.GetGenresMapping;

/// <summary>Returns all genres with <see cref="GenreStatus.Unverified"/> status,
/// including their existing translations for all content languages.</summary>
public sealed record GetGenreMappingsQuery : IRequest<IReadOnlyList<GenreMappingDto>>;
