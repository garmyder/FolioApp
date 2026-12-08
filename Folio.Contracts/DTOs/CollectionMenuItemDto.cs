// Folio.Contracts/DTOs/CollectionMenuItemDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// A single entry in the "Collections..." context submenu.
/// </summary>
public sealed record CollectionMenuItemDto(long CollectionId, string Name);
