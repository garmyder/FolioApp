// src/Application/Genres/Queries/GetVerifiableParents/GetVerifiableParentsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Genres.Queries.GetVerifiableParents;

/// <summary>Returns all top-level system genres that can be assigned as a parent
/// when verifying an unrecognized genre.</summary>
/// <param name="LanguageCode">Display language for genre names (falls back to "en").</param>
public sealed record GetVerifiableParentsQuery(string LanguageCode)
    : IRequest<IReadOnlyList<GenreParentDto>>;
