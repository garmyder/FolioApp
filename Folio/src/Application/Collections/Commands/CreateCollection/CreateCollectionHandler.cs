// src/Application/Collections/Commands/CreateCollection/CreateCollectionHandler.cs

using Folio.Core.Domain;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.Application.Collections.Commands.CreateCollection;

internal sealed class CreateCollectionHandler(IUnitOfWork uow)
    : IRequestHandler<CreateCollectionCommand, long> {
    public async Task<long> Handle(CreateCollectionCommand request, CancellationToken ct) {
        var name = request.Name.Trim();

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Collection name cannot be empty.", nameof(request));

        if (await uow.Collections.ExistsByNameAsync(name, excludeCollectionId: null, ct))
            throw new InvalidOperationException($"A collection named '{name}' already exists.");

        var collection = new Collection(name, request.Description?.Trim());

        await uow.Collections.AddAsync(collection, ct);
        await uow.SaveChangesAsync(ct);

        return collection.CollectionId;
    }
}
