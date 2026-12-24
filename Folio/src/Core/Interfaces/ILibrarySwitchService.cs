// src/Core/Interfaces/ILibrarySwitchService.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Switches the active library file at runtime ("hot-swap"): validates and migrates the
/// target file, disables and resets every loaded plugin against it, repoints
/// <see cref="ICurrentLibraryContext"/>, then re-activates plugins and records the new
/// path via <see cref="ILibraryRegistryService"/>. Broadcasts a MediatR notification
/// afterward so open ViewModels (authors list, tabs) can reload from the new library.
///
/// A single method serves both "Create Library" and "Open Library" — migration is
/// idempotent (already run unconditionally on every app startup), so a brand-new file
/// and a pre-existing one follow the identical sequence. The only difference is whether
/// <paramref name="dbFilePath"/> existed before the call.
/// </summary>
public interface ILibrarySwitchService {
    /// <summary>
    /// No-op if <paramref name="dbFilePath"/> is already the active library.
    /// Validates and migrates the target file *before* disabling any plugin — a failure here
    /// (corrupted file, incompatible schema) leaves the current library and all plugins
    /// untouched. Once past validation, a single plugin failing to re-activate is logged and
    /// that plugin is removed and stays unavailable until the next restart — it does not abort the switch for the rest,
    /// mirroring startup's plugin-loading behavior.
    /// </summary>
    Task SwitchToAsync(string dbFilePath, CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes a library file and its SQLite sidecar files (-wal, -shm, -journal)
    /// from disk. Throws <see cref="InvalidOperationException"/> if <paramref name="dbFilePath"/>
    /// is the currently active library — callers must filter it out beforehand (e.g. from
    /// <see cref="ILibraryRegistryService.RecentLibraries"/>, which already excludes it).
    /// Does not touch <see cref="ILibraryRegistryService"/> — callers call
    /// <see cref="ILibraryRegistryService.ForgetAsync"/> themselves once deletion succeeds.
    /// </summary>
    Task DeleteLibraryFileAsync(string dbFilePath, CancellationToken ct = default);

    /// <summary>
    /// Renames the active library file to <paramref name="newDbFilePath"/>, restarting plugins around the move.
    /// Waits for a running import or dropbox pass to finish.
    /// </summary>
    Task RenameCurrentAsync(string newDbFilePath, CancellationToken ct = default);
}
