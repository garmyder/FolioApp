// Folio.Plugins.Opds/Library/BookLookup.cs

using Folio.Contracts.DTOs;

namespace Folio.Plugins.Opds.Library;

/// <summary>
/// Asks the library which of the books it already has: one flag per key, in the order of the keys.
/// In the plugin this is the host's catalog API (<c>host.Catalog.FindExistingBooksAsync</c>).
/// </summary>
public delegate Task<IReadOnlyList<bool>> BookLookup(IReadOnlyList<BookKey> keys, CancellationToken ct);
