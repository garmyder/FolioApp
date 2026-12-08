// Folio.Contracts/DTOs/CollectionDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// Read-model for a collection, used to populate the collections list in the UI.
/// </summary>
public sealed record CollectionDto(
    long CollectionId,
    string Name,
    string? Description,
    int BookCount);
