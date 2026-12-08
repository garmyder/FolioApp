// src/Infrastructure/Services/LibraryRegistryService.cs

using System.IO;
using Folio.Core.Interfaces;
using Folio.Core.Settings;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Persists the active library path and the MRU list of known library filesа
/// via <see cref="ISettingsService"/>. See <see cref="ILibraryRegistryService"/> for contract details.
/// </summary>
public sealed class LibraryRegistryService : ILibraryRegistryService {
    private readonly AppSettings _settings;
    private readonly ISettingsService _settingsService;

    public LibraryRegistryService(AppSettings settings, ISettingsService settingsService) {
        _settings = settings;
        _settingsService = settingsService;
    }

    public string? CurrentLibraryPath => _settings.CurrentLibraryFilePath;

    public IReadOnlyList<string> RecentLibraries => _settings.RecentLibraries;

    public async Task<string?> ResolveStartupLibraryAsync(string legacyDefaultPath, CancellationToken ct = default) {
        var pruned = PruneMissing();

        var current = _settings.CurrentLibraryFilePath;
        if (current is not null && File.Exists(current))
            return current;

        // No valid current path — try the legacy single-library default (upgrade scenario).
        if (File.Exists(legacyDefaultPath)) {
            SetCurrentInternal(legacyDefaultPath);
            await PersistAsync();
            return legacyDefaultPath;
        }

        // Fall back to the most recently used surviving entry, if any.
        var fallback = _settings.RecentLibraries.FirstOrDefault();
        if (fallback is not null) {
            SetCurrentInternal(fallback);
            await PersistAsync();
            return fallback;
        }

        if (pruned)
            await PersistAsync();

        return null;
    }

    public async Task SetCurrentLibraryAsync(string path, CancellationToken ct = default) {
        SetCurrentInternal(path);
        await PersistAsync();
    }

    public async Task ForgetAsync(string path, CancellationToken ct = default) {
        var removedFromRecent = _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, path)) > 0;
        var removedFolders = RemoveFolderEntries(path);

        if (IsSamePath(_settings.CurrentLibraryFilePath, path))
            _settings.CurrentLibraryFilePath = null;

        if (removedFromRecent || removedFolders || _settings.CurrentLibraryFilePath is null)
            await PersistAsync();
    }

    /// <summary>
    /// Removes recent-list entries whose files no longer exist, along with their
    /// associated import-folder and dropbox-folder entries. Returns whether anything changed.
    /// </summary>
    private bool PruneMissing() {
        var missing = _settings.RecentLibraries.Where(p => !File.Exists(p)).ToList();
        if (missing.Count == 0) return false;

        _settings.RecentLibraries.RemoveAll(missing.Contains);
        foreach (var path in missing)
            RemoveFolderEntries(path);

        return true;
    }

    /// <summary>
    /// Removes the per-library folder entries (import and dropbox) keyed by <paramref name="path"/>.
    /// Returns whether anything was removed.
    /// </summary>
    private bool RemoveFolderEntries(string path) {
        // Non-short-circuit on purpose: both dictionaries must be cleaned.
        var importRemoved = _settings.ImportFolderByLibrary.Remove(path);
        var dropboxRemoved = _settings.DropboxFolderByLibrary.Remove(path);
        return importRemoved || dropboxRemoved;
    }

    /// <summary>Moves <paramref name="path"/> to the front of the MRU list and marks it current.</summary>
    private void SetCurrentInternal(string path) {
        _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, path));
        _settings.RecentLibraries.Insert(0, path);
        _settings.CurrentLibraryFilePath = path;
    }

    private static bool IsSamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private Task PersistAsync() => _settingsService.SaveAsync(_settings);
}
