// src/Application/Genres/Queries/GetAllGenres/GetAllGenresQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Genres.Queries.GetAllGenres;

public sealed record GetAllGenresQuery : IRequest<IReadOnlyList<GenreDto>>;
