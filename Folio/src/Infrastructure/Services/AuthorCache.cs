// src/Infrastructure/Services/AuthorCache.cs

using Folio.Core.Domain;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Folio.Infrastructure.Services;

/// <summary>Session-scoped cache that deduplicates authors during a single import run.</summary>
internal sealed class AuthorCache {
    /// <summary>Last name of the shared placeholder author used when an author name is entirely blank.</summary>
    internal const string UnknownLastName = "Unknown";

    /// <summary>Whether the author is the shared "Unknown" placeholder (no first name, last name "Unknown").</summary>
    internal static bool IsUnknown(Author author)
        => string.IsNullOrWhiteSpace(author.FirstName)
           && string.Equals(author.LastName, UnknownLastName, StringComparison.OrdinalIgnoreCase);

    private readonly LibraryDbContext _db;
    private readonly Dictionary<string, Author> _cache;

    private AuthorCache(LibraryDbContext db, Dictionary<string, Author> cache) {
        _db = db;
        _cache = cache;
    }

    /// <summary>
    /// Preloads every existing author with a single query, eliminating the per-author
    /// FirstOrDefaultAsync round-trip that previously ran for each distinct author
    /// encountered during import — an N+1 pattern, costly for libraries with hundreds
    /// or thousands of distinct authors.
    /// </summary>
    public static async Task<AuthorCache> CreateAsync(LibraryDbContext db, CancellationToken ct) {
        var existing = await db.Authors.ToListAsync(ct);

        var cache = new Dictionary<string, Author>();
        // TryAdd (not ToDictionary) tolerates any pre-existing duplicate LastName/FirstName
        // combos in the DB instead of throwing — keeps the first match, same as the old
        // FirstOrDefaultAsync semantics.
        foreach (var author in existing)
            cache.TryAdd(BuildKey(author.LastName, author.FirstName), author);

        return new AuthorCache(db, cache);
    }

    public async Task<Author> GetOrCreateAsync(AuthorMetadata meta, CancellationToken ct) {
        var firstName = string.IsNullOrWhiteSpace(meta.FirstName) ? null : meta.FirstName.Trim();
        var lastName = string.IsNullOrWhiteSpace(meta.LastName) ? null : meta.LastName.Trim();

        if (firstName is null && lastName is null) {
            lastName = UnknownLastName;
        } else if (lastName is null && firstName is not null) {
            lastName = firstName;
            firstName = null;
        }

        var key = BuildKey(lastName!, firstName);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        // Not in the preloaded set and not created earlier this session — genuinely new.
        var author = new Author(firstName, lastName!, meta.MiddleName);
        await _db.Authors.AddAsync(author, ct);

        _cache[key] = author;
        return author;
    }

    private static string BuildKey(string lastName, string? firstName)
        => $"{lastName.ToLowerInvariant()}|{firstName?.ToLowerInvariant()}";
}
