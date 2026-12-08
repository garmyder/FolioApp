// src/Application/Collections/Commands/CreateCollection/CreateCollectionCommand.cs

using MediatR;

namespace Folio.Application.Collections.Commands.CreateCollection;

/// <summary>
/// Creates a new collection with the given name and optional description.
/// </summary>
/// <param name="Name">Display name of the collection. Must be unique (case-insensitive).</param>
/// <param name="Description">Optional free-text description.</param>
public sealed record CreateCollectionCommand(string Name, string? Description = null)
    : IRequest<long>;
