// src/Application/Collections/Commands/AddBooksToCollection/AddBooksToCollectionHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Commands.AddBooksToCollection;

internal sealed class AddBooksToCollectionHandler(IUnitOfWork uow)
    : IRequestHandler<AddBooksToCollectionCommand> {
    public async Task Handle(AddBooksToCollectionCommand request, CancellationToken ct) {
        if (request.BookIds.Count == 0) return;

        _ = await uow.Collections.GetByIdAsync(request.CollectionId, ct)
            ?? throw new KeyNotFoundException($"Collection with ID {request.CollectionId} was not found.");

        await uow.Books.AddBooksToCollectionAsync(request.BookIds, request.CollectionId, ct);
        await uow.SaveChangesAsync(ct);
    }
}
