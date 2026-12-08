// src/Infrastructure/Services/ImportSessionFactory.cs

using Folio.Core.Interfaces;
using Folio.Formats.Abstractions;
using Folio.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Creates <see cref="ImportSession"/> instances against the current scope's library database.
/// Register as Scoped: a session must share the caller's <see cref="LibraryDbContext"/>
/// (and therefore its transaction).
/// </summary>
internal sealed class ImportSessionFactory(
    LibraryDbContext db,
    IFormatRegistry registry,
    ILogger<ImportSession> logger,
    ILogger<LookupCache> lookupLogger,
    INewAuthorsTracker newAuthors) {
    /// <summary>Loads the library indexes and caches and returns a ready session.</summary>
    public Task<ImportSession> CreateAsync(CancellationToken ct = default) =>
        ImportSession.CreateAsync(db, registry, logger, lookupLogger, newAuthors, ct);

    /// <summary>Returns a session that loads the library index only when a file needs it (dropbox import).</summary>
    public ImportSession CreateDeferred() =>
        ImportSession.Create(db, registry, logger, lookupLogger, newAuthors);
}
