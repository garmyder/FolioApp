// src/Infrastructure/Services/ImportSession.cs

using System.IO;
using Folio.Core.Domain;
using Folio.Core.Interfaces;
using Folio.Formats.Abstractions;
using Folio.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <summary>
/// One import pass over a stream of scanned files: holds the library lookup indexes and caches
/// and turns each <see cref="ScannedFile"/> into an Added / Updated / Skipped / Failed outcome.
/// Shared by the manual import and the dropbox import, so book-creation rules live in one place.
/// Does not own the transaction: the caller saves through <see cref="SaveChangesAsync"/>, which also
/// reports the authors whose book lists changed to <see cref="INewAuthorsTracker"/>.
/// </summary>
internal sealed class ImportSession {
    // Blank author metadata: AuthorCache maps it to the shared "Unknown" author.
    private static readonly AuthorMetadata UnknownAuthor = new(null, null, null);

    private readonly LibraryDbContext _db;
    private readonly IFormatRegistry _registry;
    private readonly ILogger _logger;
    private readonly ILogger<LookupCache> _lookupLogger;
    private readonly INewAuthorsTracker _newAuthors;
    // Authors whose book list changed since the last save; reference equality, because new authors have no id yet.
    private readonly HashSet<Author> _touchedAuthors = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, Book> _hashIndex = new();
    private readonly Dictionary<string, Book> _pathIndex = new();
    private readonly List<string> _errors = [];
    private int _added, _updated, _skipped, _failed;

    // Assigned by EnsureIndexAsync, which runs before any member that reads them.
    private AuthorCache _authorCache = null!;
    private LookupCache _lookupCache = null!;
    private bool _indexLoaded;

    private ImportSession(
        LibraryDbContext db, IFormatRegistry registry, ILogger logger,
        ILogger<LookupCache> lookupLogger, INewAuthorsTracker newAuthors) {
        _db = db;
        _registry = registry;
        _logger = logger;
        _lookupLogger = lookupLogger;
        _newAuthors = newAuthors;
    }

    /// <summary>Creates a session with the library index already loaded (manual import).</summary>
    internal static async Task<ImportSession> CreateAsync(
        LibraryDbContext db, IFormatRegistry registry, ILogger logger,
        ILogger<LookupCache> lookupLogger, INewAuthorsTracker newAuthors, CancellationToken ct) {
        var session = Create(db, registry, logger, lookupLogger, newAuthors);
        await session.EnsureIndexAsync(ct);
        return session;
    }

    /// <summary>
    /// Creates a session whose library index is loaded on the first file that needs it
    /// (<see cref="ProcessAsync"/>), so a pass that imports nothing never pays for it.
    /// </summary>
    internal static ImportSession Create(
        LibraryDbContext db, IFormatRegistry registry, ILogger logger,
        ILogger<LookupCache> lookupLogger, INewAuthorsTracker newAuthors) =>
        new(db, registry, logger, lookupLogger, newAuthors);

    /// <summary>Loads the library indexes and caches once; a no-op while they are loaded.</summary>
    public async Task EnsureIndexAsync(CancellationToken ct) {
        if (_indexLoaded) return;

        // Single pass over Books with Authors and Genres eagerly loaded. The Updated/Skipped branches
        // rewrite both collections in place (SyncAuthorsAsync, Book.UpdateGenres): an unloaded
        // collection looks empty to EF, so stale links are never removed and links that already
        // exist in the DB get re-inserted, violating the unique constraints.
        // Split query avoids an Authors x Genres cartesian product per book.
        var books = await _db.Books
            .AsSplitQuery()
            .Include(b => b.Authors)
            .Include(b => b.Genres)
            .ToListAsync(ct);
        _authorCache = await AuthorCache.CreateAsync(_db, ct);
        _lookupCache = await LookupCache.CreateAsync(_db, _lookupLogger, ct);

        _hashIndex.Clear();
        _pathIndex.Clear();

        foreach (var book in books.Where(b => b.FileHash != null))
            _hashIndex.TryAdd(book.FileHash!, book); // tolerate pre-existing duplicate hashes in the DB

        foreach (var book in books)
            _pathIndex.Add(book.FilePath, book);

        _indexLoaded = true;
    }

    /// <summary>
    /// Returns the subset of <paramref name="hashes"/> that already belongs to a library book.
    /// One narrow query that materializes no books, so it does not load the index.
    /// </summary>
    public async Task<HashSet<string>> FindExistingHashesAsync(
        IEnumerable<string> hashes, CancellationToken ct) {
        var candidates = hashes.Distinct().ToList();
        if (candidates.Count == 0) return [];

        var found = await _db.Books
            .AsNoTracking()
            .Where(b => b.FileHash != null && candidates.Contains(b.FileHash))
            .Select(b => b.FileHash!)
            .ToListAsync(ct);

        return [.. found];
    }

    /// <summary>
    /// Drops the unsaved changes of a failed file together with the index built on top of them;
    /// the index is reloaded from the database by the next file that needs it.
    /// </summary>
    public void DiscardPending() {
        _db.ChangeTracker.Clear();
        _touchedAuthors.Clear();
        _hashIndex.Clear();
        _pathIndex.Clear();
        _indexLoaded = false;
    }

    /// <summary>Builds the final report; <paramref name="removed"/> is counted by the caller.</summary>
    public IImportReport BuildReport(int removed = 0) =>
        new(_added, _updated, _skipped, removed, _failed, _errors);

    /// <summary>
    /// Marks the authors of books that the caller removes from the library (not saved here).
    /// Their book lists changed, so they are highlighted like authors that received books.
    /// </summary>
    public void RecordRemoved(IEnumerable<Book> books) {
        foreach (var author in books.SelectMany(b => b.Authors))
            _touchedAuthors.Add(author);
    }

    /// <summary>
    /// Saves the pending changes, then reports the authors whose book lists changed since the
    /// previous save to the new-authors tracker. New authors get their ids only during the save,
    /// so the report cannot happen earlier.
    /// </summary>
    public async Task SaveChangesAsync(CancellationToken ct) {
        await _db.SaveChangesAsync(ct);

        _newAuthors.Mark(_touchedAuthors.Select(a => a.AuthorId));
        _touchedAuthors.Clear();
    }

    /// <summary>
    /// Applies one scanned file to the library (in memory, not saved) and returns the outcome
    /// as a progress event.
    /// </summary>
    public async Task<ImportProgressEvent> ProcessAsync(ScannedFile file, CancellationToken ct) {
        if (file.Error is not null)
            return RecordFailure(file.FilePath, file.Error);

        await EnsureIndexAsync(ct); // no-op when the index is already loaded

        var meta = file.Metadata!;
        var authorName = FormatAuthor(meta.Authors.FirstOrDefault());

        LogParsedMetadata(file, meta);

        if (_hashIndex.TryGetValue(file.FileHash, out var unchanged)) {
            // File content is unchanged, but author associations can still have drifted
            // from it — e.g. deleting an author from the Authors tab removes only their
            // sole-authored books; a co-authored book stays in the DB with a stale author
            // list. Re-sync on every pass so a plain re-import recovers it automatically.
            await SyncAuthorsAsync(unchanged, meta.Authors, ct);

            _skipped++;
            return new ImportProgressEvent(ImportStatus.Skipped, file.FilePath, unchanged.Title, authorName);
        }

        if (_pathIndex.TryGetValue(file.FilePath, out var byPath)) {
            await UpdateBookAsync(byPath, file, meta, ct);

            _updated++;
            return new ImportProgressEvent(ImportStatus.Updated, file.FilePath, meta.Title, authorName);
        }

        await AddBookAsync(file, meta, ct);

        _added++;
        return new ImportProgressEvent(ImportStatus.Added, file.FilePath, meta.Title, authorName);
    }

    // ── Branches ──────────────────────────────────────────────────────────

    private async Task UpdateBookAsync(Book book, ScannedFile file, BookMetadata meta, CancellationToken ct) {
        var langId = await _lookupCache.GetOrCreateLanguageIdAsync(meta.Language, ct);
        var seriesId = await _lookupCache.GetOrCreateSeriesIdAsync(meta.SeriesName, ct);

        book.UpdateFromScan(
            meta.Title, meta.Annotation, meta.Published, file.FileHash,
            seriesId, meta.SeriesNumber, langId);

        var genres = await _lookupCache.GetGenresAsync(meta.Genres, ct);
        book.UpdateGenres(genres);

        await SyncAuthorsAsync(book, meta.Authors, ct);
    }

    private async Task AddBookAsync(ScannedFile file, BookMetadata meta, CancellationToken ct) {
        var book = await CreateBookAsync(file, meta, ResolveFormat(file.FilePath), ct);
        var genres = await _lookupCache.GetGenresAsync(meta.Genres, ct);
        book.UpdateGenres(genres);
        await _db.Books.AddAsync(book, ct);

        // Index the new book, so a later identical file in the same pass is seen as a duplicate.
        _hashIndex.TryAdd(file.FileHash, book);
        _pathIndex.TryAdd(file.FilePath, book);

        await SyncAuthorsAsync(book, meta.Authors, ct);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private async Task<Book> CreateBookAsync(
        ScannedFile file, BookMetadata meta, FormatId format, CancellationToken ct) {
        var langId = await _lookupCache.GetOrCreateLanguageIdAsync(meta.Language, ct);
        var seriesId = await _lookupCache.GetOrCreateSeriesIdAsync(meta.SeriesName, ct);

        var title = string.IsNullOrWhiteSpace(meta.Title)
            ? Path.GetFileNameWithoutExtension(file.FilePath)
            : meta.Title;

        var book = new Book(
            title: title,
            filePath: file.FilePath,
            addedDate: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            format: format,
            seriesId: seriesId,
            seriesNumber: meta.SeriesNumber,
            languageId: langId,
            annotation: meta.Annotation,
            cover: meta.CoverBytes,
            published: meta.Published);

        book.SetFileHash(file.FileHash);
        return book;
    }

    /// <summary>
    /// Resolves the format of a scanned file (or archive entry) through the module registry.
    /// </summary>
    private FormatId ResolveFormat(string filePath) =>
        _registry.Match(filePath)?.Format.Id
        ?? throw new NotSupportedException($"Format '{Path.GetExtension(filePath)}' is not supported.");

    /// <summary>
    /// Resolves the file's author list via the session cache and applies it to the book
    /// as the source of truth. Single place author associations are written during import —
    /// used by all three branches (Added / Updated / Skipped) for consistency.
    /// The shared "Unknown" author is only a placeholder: a book that still has no author afterward
    /// gets it, so it is never hidden from author-based views, and it is dropped again as soon as a
    /// real author is linked. A plain re-import therefore heals such books in both directions.
    /// Every link added or removed here also marks its author as touched (see <see cref="SaveChangesAsync"/>).
    /// </summary>
    private async Task SyncAuthorsAsync(
        Book book, IReadOnlyList<AuthorMetadata> authorMeta, CancellationToken ct) {
        foreach (var am in authorMeta) {
            var author = await _authorCache.GetOrCreateAsync(am, ct);

            // Guards against duplicate/blank <author> entries in the source file collapsing
            // to the same cached Author instance and being linked to the same book twice.
            if (!book.Authors.Contains(author)) {
                book.Authors.Add(author);
                _touchedAuthors.Add(author);
            }
        }

        // Decided on the book's links, not on authorMeta: this method only adds, so a book that
        // already has real authors must not receive the placeholder when a file yields none.
        var placeholders = book.Authors.Where(AuthorCache.IsUnknown).ToList();

        if (placeholders.Count < book.Authors.Count) {
            foreach (var placeholder in placeholders) {
                book.Authors.Remove(placeholder);
                _touchedAuthors.Add(placeholder);
            }
        } else if (book.Authors.Count == 0) {
            var unknown = await _authorCache.GetOrCreateAsync(UnknownAuthor, ct);
            book.Authors.Add(unknown);
            _touchedAuthors.Add(unknown);
        }
    }

    private static string? FormatAuthor(AuthorMetadata? a) =>
        a is null ? null : $"{a.LastName} {a.FirstName}".Trim();

    /// <summary>
    /// Emits a full structured dump of parsed metadata at Debug level, so any import
    /// discrepancy (missing language, garbled author, wrong genre count) can be traced
    /// back to the exact source file without re-running the import.
    /// Also raises Warning-level flags for known problem patterns (missing language,
    /// empty/zero authors) so they're visible even with Debug logging turned off.
    /// </summary>
    private void LogParsedMetadata(ScannedFile file, BookMetadata meta) {
        _logger.LogDebug(
            "Parsed | File: {FilePath} | Title: {Title} | Language: {Language} | " +
            "Series: {SeriesName} #{SeriesNumber} | Genres: {Genres} | Authors: {@Authors} | " +
            "Published: {Published} | ISBN: {Isbn} | HasCover: {HasCover}",
            file.FilePath,
            meta.Title,
            meta.Language ?? "(none)",
            meta.SeriesName ?? "(none)",
            meta.SeriesNumber ?? "(none)",
            meta.Genres.Count > 0 ? string.Join(", ", meta.Genres) : "(none)",
            meta.Authors,
            meta.Published ?? "(none)",
            meta.Isbn ?? "(none)",
            meta.CoverBytes is not null);

        if (string.IsNullOrWhiteSpace(meta.Language))
            _logger.LogWarning(
                "No language detected — File: {FilePath} | Title: {Title}",
                file.FilePath, meta.Title);

        if (meta.Authors.Count == 0)
            _logger.LogWarning(
                "No authors parsed at all — book will be assigned to the 'Unknown' author. File: {FilePath} | Title: {Title}",
                file.FilePath, meta.Title);

        foreach (var author in meta.Authors) {
            if (string.IsNullOrWhiteSpace(author.FirstName) && string.IsNullOrWhiteSpace(author.LastName))
                _logger.LogWarning(
                    "Empty author name — will fall back to 'Unknown'. File: {FilePath} | Title: {Title} | Raw: {@Author}",
                    file.FilePath, meta.Title, author);
        }
    }

    /// <summary>
    /// Whether a book with this content hash is already in the library or was added in this pass.
    /// Meaningful only while the index is loaded; use <see cref="FindExistingHashesAsync"/> before that.
    /// </summary>
    public bool ContainsHash(string hash) => _hashIndex.ContainsKey(hash);

    /// <summary>
    /// Records a file that could not be imported and returns the matching progress event.
    /// <see cref="LogLevel.None"/> counts the failure without writing it to the log.
    /// </summary>
    public ImportProgressEvent RecordFailure(string filePath, string error, LogLevel level = LogLevel.Warning) {
        _failed++;
        _errors.Add($"{filePath}: {error}");

        if (level != LogLevel.None)
            _logger.Log(level, "Import failed for {File}: {Error}", filePath, error);

        return new ImportProgressEvent(ImportStatus.Failed, filePath, null, null, error);
    }

    /// <summary>Counts a file that is already in the library and is left untouched.</summary>
    public void RecordSkipped() => _skipped++;
}
