// Folio.Naming/PlaceholderResolutionException.cs

namespace Folio.Naming;

/// <summary>
/// Thrown by a placeholder provider when it cannot produce a value for a given book —
/// e.g. a single-author placeholder used on a book with more than one author.
/// </summary>
public sealed class PlaceholderResolutionException(string message) : Exception(message);
