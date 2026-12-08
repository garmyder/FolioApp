// src/Core/Interfaces/ICurrentLibraryContext.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Mutable singleton holding the currently active library's connection string.
/// Read inside the <c>AddDbContext</c> options callback in <c>DependencyInjection.cs</c>,
/// which — because <c>DbContextOptions&lt;LibraryDbContext&gt;</c> is registered Scoped —
/// re-evaluates it on every new <see cref="Microsoft.Extensions.DependencyInjection.IServiceScopeFactory"/>
/// scope. Changing <see cref="DbFilePath"/> therefore takes effect for the next scope created,
/// without rebuilding the DI container.
/// While no library is active (first run, before the user creates one), <see cref="DbFilePath"/>
/// is null and <see cref="ConnectionString"/> throws, so nothing can touch a database by accident.
/// </summary>
public interface ICurrentLibraryContext {
    /// <summary>Full path to the active library (.db) file; null while no library is active.</summary>
    string? DbFilePath { get; }

    /// <summary>Whether a library is active, i.e. <see cref="DbFilePath"/> is not null.</summary>
    bool HasLibrary { get; }

    /// <summary>SQLite connection string derived from <see cref="DbFilePath"/>.</summary>
    /// <exception cref="InvalidOperationException">No library is active.</exception>
    string ConnectionString { get; }

    /// <summary>
    /// Points the context at a different library file. Must only be called by
    /// <c>LibrarySwitchService</c>, after every plugin has been disabled and no
    /// in-flight scope still needs the previous connection.
    /// </summary>
    void SetLibrary(string dbFilePath);
}
