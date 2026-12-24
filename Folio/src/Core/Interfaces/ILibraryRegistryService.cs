// src/Core/Interfaces/ILibraryRegistryService.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Tracks the currently active library file and the MRU list of known library files.
/// Single source of truth for "which .db is open" and "what else is available" —
/// consumed by startup resolution, the Create/Open Library commands, and any
/// future "Open Recent" menu.
/// </summary>
public interface ILibraryRegistryService {
    /// <summary>
    /// Full path to the currently active library file.
    /// <c>null</c> until <see cref="ResolveStartupLibraryAsync"/> or
    /// <see cref="SetCurrentLibraryAsync"/> has run at least once.
    /// </summary>
    string? CurrentLibraryPath { get; }

    /// <summary>
    /// Known library files, most-recently-used first. Includes <see cref="CurrentLibraryPath"/>
    /// (always at index 0 once set) — callers building an "Open Recent" list filter it out themselves.
    /// </summary>
    IReadOnlyList<string> RecentLibraries { get; }

    /// <summary>
    /// Resolves which library to open for this session: prunes <see cref="RecentLibraries"/> entries
    /// whose files no longer exist, validates the persisted <see cref="CurrentLibraryPath"/>, and falls
    /// back in order to (1) the persisted current path if it still exists, (2) <paramref name="legacyDefaultPath"/>
    /// for pre-multi-library installs, (3) the most recent surviving entry. Persists any resulting change.
    /// Called exactly once, at startup.
    /// </summary>
    /// <param name="legacyDefaultPath">
    /// Path used by single-library versions of the app, offered as a fallback when no
    /// current/recent library is recorded yet (upgrade scenario).
    /// </param>
    /// <returns>The resolved library path, or <c>null</c> if none exists (caller should prompt Create Library).</returns>
    Task<string?> ResolveStartupLibraryAsync(string legacyDefaultPath, CancellationToken ct = default);

    /// <summary>
    /// Marks <paramref name="path"/> as the active library: moves it to the front of
    /// <see cref="RecentLibraries"/> (adding it if new) and persists settings.
    /// Called only after a library switch has already succeeded — never before,
    /// so a failed switch cannot corrupt the registry.
    /// </summary>
    Task SetCurrentLibraryAsync(string path, CancellationToken ct = default);

    /// <summary>Removes a path from <see cref="RecentLibraries"/> and persists settings.</summary>
    Task ForgetAsync(string path, CancellationToken ct = default);

    /// <summary>
    /// Points the registry to <paramref name="newPath"/> after the active library file was renamed,
    /// carries over its per-library settings and persists them.
    /// </summary>
    Task RenameCurrentAsync(string newPath, CancellationToken ct = default);
}
