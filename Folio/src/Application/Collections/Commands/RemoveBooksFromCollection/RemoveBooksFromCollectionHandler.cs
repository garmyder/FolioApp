// src/Application/Collections/Commands/RemoveBooksFromCollection/RemoveBooksFromCollectionHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Commands.RemoveBooksFromCollection;

internal sealed class RemoveBooksFromCollectionHandler(IUnitOfWork uow)
    : IRequestHandler<RemoveBooksFromCollectionCommand> {
    public async Task Handle(RemoveBooksFromCollectionCommand request, CancellationToken ct) {
        if (request.BookIds.Count == 0) return;

        await uow.Books.RemoveBooksFromCollectionAsync(request.BookIds, request.CollectionId, ct);
        await uow.SaveChangesAsync(ct);
    }
}
