// Folio.Plugins.Opds/Library/LibraryLookup.cs

using Folio.Contracts.DTOs;
using Folio.Plugins.Opds.Feed;

namespace Folio.Plugins.Opds.Library;

/// <summary>Finds which catalog entries are already in the library, in one request for the whole list.</summary>
internal static class LibraryLookup {
    /// <summary>
    /// Returns one flag per entry, in the order of the entries. A book without authors cannot be matched, so it is
    /// not sent and gets false. A failing lookup (no library is open, a query error, cancellation) gives all false:
    /// the mark is only a hint and must never get in the way of browsing.
    /// </summary>
    public static async Task<IReadOnlyList<bool>> FindAsync(
        BookLookup lookup, IReadOnlyList<OpdsEntry> books, CancellationToken ct) {
        var result = new bool[books.Count];

        var sent = Enumerable.Range(0, books.Count).Where(i => books[i].Authors.Count > 0).ToList();
        if (sent.Count == 0)
            return result;

        try {
            var keys = sent.Select(i => new BookKey(books[i].Title, books[i].Authors)).ToList();
            var found = await lookup(keys, ct);

            if (found.Count != keys.Count)
                return new bool[books.Count]; // an answer that does not fit the question is not trusted

            for (var n = 0; n < sent.Count; n++)
                result[sent[n]] = found[n];

            return result;
        } catch (Exception) {
            // Deliberately broad: whatever went wrong on the library side, the page simply gets no marks.
            return new bool[books.Count];
        }
    }
}
