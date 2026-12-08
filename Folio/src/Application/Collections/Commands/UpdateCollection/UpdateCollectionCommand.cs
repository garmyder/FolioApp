// src/Application/Collections/Commands/UpdateCollection/UpdateCollectionCommand.cs

using MediatR;

namespace Folio.Application.Collections.Commands.UpdateCollection;

/// <summary>
/// Renames a collection and/or updates its description.
/// </summary>
public sealed record UpdateCollectionCommand(long CollectionId, string Name, string? Description = null)
    : IRequest;
