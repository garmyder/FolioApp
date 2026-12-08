// src/UI/ViewModels/CollectionTagVm.cs

namespace Folio.UI.ViewModels;

/// <summary>
/// Lightweight tag representing a single collection a book belongs to.
/// Used by <see cref="BookDetailsVm.Collections"/> for the grid row and
/// the book detail panel; carries the ID so future UI (e.g. click-to-navigate)
/// doesn't require remodeling.
/// </summary>
public sealed record CollectionTagVm(long CollectionId, string Name);
