// src/Application/Collections/Commands/UpdateCollection/UpdateCollectionHandler.cs

using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Commands.UpdateCollection;

internal sealed class UpdateCollectionHandler(IUnitOfWork uow)
    : IRequestHandler<UpdateCollectionCommand> {
    public async Task Handle(UpdateCollectionCommand request, CancellationToken ct) {
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Collection name cannot be empty.", nameof(request));

        var collection = await uow.Collections.GetByIdAsync(request.CollectionId, ct)
                         ?? throw new KeyNotFoundException($"Collection with ID {request.CollectionId} was not found.");

        if (await uow.Collections.ExistsByNameAsync(name, request.CollectionId, ct))
            throw new InvalidOperationException($"A collection named '{name}' already exists.");

        collection.UpdateName(name);
        collection.UpdateDescription(request.Description?.Trim());

        await uow.SaveChangesAsync(ct);
    }
}
