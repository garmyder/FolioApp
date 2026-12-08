// src/Application/Collections/Commands/DeleteCollection/DeleteCollectionHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Commands.DeleteCollection;

internal sealed class DeleteCollectionHandler(IUnitOfWork uow)
    : IRequestHandler<DeleteCollectionCommand> {
    public async Task Handle(DeleteCollectionCommand request, CancellationToken ct) {
        var collection = await uow.Collections.GetByIdAsync(request.CollectionId, ct)
                         ?? throw new KeyNotFoundException($"Collection with ID {request.CollectionId} was not found.");

        // Book-collection links are removed automatically via cascade delete
        // configured in BookCollectionConfiguration; books themselves are not affected.
        uow.Collections.Delete(collection);

        await uow.SaveChangesAsync(ct);
    }
}
