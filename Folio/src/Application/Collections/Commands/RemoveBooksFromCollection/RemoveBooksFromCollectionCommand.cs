// src/Application/Collections/Commands/RemoveBooksFromCollection/RemoveBooksFromCollectionCommand.cs

using MediatR;

namespace Folio.Application.Collections.Commands.RemoveBooksFromCollection;

/// <summary>
/// Removes one or more books from a collection. The books themselves are not deleted.
/// </summary>
public sealed record RemoveBooksFromCollectionCommand(IReadOnlyList<long> BookIds, long CollectionId) : IRequest;
