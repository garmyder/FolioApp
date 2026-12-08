// src/Application/Collections/Commands/DeleteCollection/DeleteCollectionCommand.cs

using MediatR;

namespace Folio.Application.Collections.Commands.DeleteCollection;

/// <summary>
/// Deletes a collection. Book-collection links are removed via cascade delete;
/// the books themselves are not affected.
/// </summary>
public sealed record DeleteCollectionCommand(long CollectionId) : IRequest;
