// src/Application/Genres/Commands/SaveVerifiedGenres/SaveVerifiedGenresCommand.cs

using Folio.Contracts;
using MediatR;

namespace Folio.Application.Genres.Commands.SaveVerifiedGenres;

/// <summary>Batch-verifies a set of unrecognized genres: assigns parent, upserts translations,
/// and promotes status to <see cref="GenreStatus.Verified"/>.
/// Items without a <see cref="GenreVerificationItem.ParentId"/> are skipped.</summary>
public sealed record SaveVerifiedGenresCommand(IReadOnlyList<GenreVerificationItem> Items)
    : IRequest;

/// <summary>Verification payload for a single genre.</summary>
/// <param name="GenreId">Genre to update.</param>
/// <param name="ParentId">Canonical parent genre id. Null = skip this item.</param>
/// <param name="Translations">All translations entered by the user, keyed by language code.
/// Empty or whitespace values are ignored.</param>
public sealed record GenreVerificationItem(
    long GenreId,
    long? ParentId,
    IReadOnlyDictionary<string, string> Translations);
