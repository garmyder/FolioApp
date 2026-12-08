// src/Application/Collections/Queries/GetCollections/GetCollectionsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Collections.Queries.GetCollections;

/// <summary>
/// Returns all collections with their book counts, used to populate the left-hand list
/// on the Collections tab.
/// </summary>
public sealed record GetCollectionsQuery : IRequest<IReadOnlyList<CollectionDto>>;
