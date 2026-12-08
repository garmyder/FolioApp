// src/Application/Genres/Commands/RegisterGenreAlias/RegisterGenreAliasCommand.cs

using MediatR;

namespace Folio.Application.Genres.Commands.RegisterGenreAlias;

/// <summary>
/// Registers <see cref="AliasGenreId"/> as an alternative code for <see cref="CanonicalGenreId"/>:
/// reassigns already-imported books from the alias genre to the canonical one, records the
/// alias, and marks the alias genre as <see cref="Folio.Contracts.GenreStatus.Aliased"/> so it
/// drops out of the mapping queue. The alias row itself is never deleted.
/// </summary>
/// <param name="AliasGenreId">The unrecognized genre being resolved as an alias.</param>
/// <param name="CanonicalGenreId">The existing genre this alias should point to.</param>
public sealed record RegisterGenreAliasCommand(long AliasGenreId, long CanonicalGenreId) : IRequest;
