// src/Infrastructure/Services/CurrentLibraryContext.cs

using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Default <see cref="ICurrentLibraryContext"/> implementation.
/// See the interface for the scoped-DbContext-options rationale.
/// </summary>
public sealed class CurrentLibraryContext : ICurrentLibraryContext {
    // Volatile: SetLibrary may run on the UI thread while a background Task.Run
    // (e.g. FiltersTab.InitializeAsync) is about to open a new scope — every reader
    // must see the latest assignment, not a stale cached value.
    private volatile string? _dbFilePath;

    /// <param name="initialDbFilePath">
    /// Path resolved by <c>ILibraryRegistryService.ResolveStartupLibraryAsync</c> before
    /// the DI container is built — passed in rather than read here, since this class
    /// has no dependency on settings or file-system resolution logic.
    /// Null on the first run, when no library exists yet.
    /// </param>
    public CurrentLibraryContext(string? initialDbFilePath) {
        _dbFilePath = initialDbFilePath;
    }

    public string? DbFilePath => _dbFilePath;

    public bool HasLibrary => _dbFilePath is not null;

    public string ConnectionString =>
        $"Data Source={_dbFilePath ?? throw new InvalidOperationException("No active library: create or open one first.")}";

    public void SetLibrary(string dbFilePath) => _dbFilePath = dbFilePath;
}
