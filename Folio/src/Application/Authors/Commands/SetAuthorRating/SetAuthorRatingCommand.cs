// src/Application/Authors/Commands/SetAuthorRating/SetAuthorRatingCommand.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Authors.Commands.SetAuthorRating;

/// <summary>
/// Sets or clears the rating of one or more authors in a single save.
/// Returns the number of authors updated.
/// </summary>
/// <param name="AuthorIds">Identifiers of the authors to update.</param>
/// <param name="Rating">New rating, or null to clear it.</param>
public sealed record SetAuthorRatingCommand(IReadOnlyList<long> AuthorIds, AuthorRating? Rating)
    : IRequest<int>;
