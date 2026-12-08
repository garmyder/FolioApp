// src/Application/Collections/Commands/AddBooksToCollection/AddBooksToCollectionCommand.cs

using MediatR;

namespace Folio.Application.Collections.Commands.AddBooksToCollection;

/// <summary>
/// Adds one or more books to a collection. Books already linked are skipped silently.
/// </summary>
public sealed record AddBooksToCollectionCommand(IReadOnlyList<long> BookIds, long CollectionId) : IRequest;
