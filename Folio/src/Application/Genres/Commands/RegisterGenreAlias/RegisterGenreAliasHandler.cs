// src/Application/Genres/Commands/RegisterGenreAlias/RegisterGenreAliasHandler.cs

using Folio.Core.Domain;
using Folio.Core.Genres;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Genres.Commands.RegisterGenreAlias;

internal sealed class RegisterGenreAliasHandler(
    IUnitOfWork uow, IUserGenreExtensionsStore genreExtensionsStore)
    : IRequestHandler<RegisterGenreAliasCommand> {
    public async Task Handle(RegisterGenreAliasCommand request, CancellationToken ct) {
        var genres = await uow.Genres.GetByIdsWithTranslationsAsync(
            [request.AliasGenreId, request.CanonicalGenreId], ct);

        var aliasGenre = genres.First(g => g.GenreId == request.AliasGenreId);
        var canonicalGenre = genres.First(g => g.GenreId == request.CanonicalGenreId);

        await uow.Genres.ReassignBookGenreAsync(aliasGenre.GenreId, canonicalGenre.GenreId, ct);

        aliasGenre.MarkAsAliased();
        uow.Genres.AddAlias(new GenreAlias(aliasGenre.Code, canonicalGenre.GenreId));

        await uow.SaveChangesAsync(ct);

        // Write-through so future libraries recognize this code as an alias immediately,
        // instead of surfacing it as unrecognized again.
        await genreExtensionsStore.AddOrUpdateAliasAsync(
            new GenreAliasEntry(aliasGenre.Code, canonicalGenre.Code), ct);
    }
}
