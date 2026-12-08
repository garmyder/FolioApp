// src/Application/Authors/Commands/SetAuthorRating/SetAuthorRatingHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Authors.Commands.SetAuthorRating;

/// <summary>
/// Applies one rating to every requested author in a single unit of work.
/// Unknown ids are ignored; returns how many authors were actually updated.
/// </summary>
internal sealed class SetAuthorRatingHandler(IUnitOfWork uow)
    : IRequestHandler<SetAuthorRatingCommand, int> {
    public async Task<int> Handle(SetAuthorRatingCommand request, CancellationToken ct) {
        var authors = await uow.Authors.GetByIdsAsync(request.AuthorIds, ct);

        foreach (var author in authors)
            author.SetRating(request.Rating);

        await uow.SaveChangesAsync(ct);
        return authors.Count;
    }
}
