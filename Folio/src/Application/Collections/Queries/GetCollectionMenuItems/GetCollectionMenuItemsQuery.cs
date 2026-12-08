// src/Application/Collections/Queries/GetCollectionMenuItems/GetCollectionMenuItemsQuery.cs

using Folio.Contracts.DTOs;
using MediatR;

namespace Folio.Application.Collections.Queries.GetCollectionMenuItems;

/// <summary>
/// Returns all collections, used to populate the "Collections..." context submenu.
/// </summary>
public sealed record GetCollectionMenuItemsQuery : IRequest<IReadOnlyList<CollectionMenuItemDto>>;
