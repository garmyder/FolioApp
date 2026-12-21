// src/Infrastructure/Services/LibraryRegistryService.cs

using System.IO;
using Folio.Core.Interfaces;
using Folio.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Persists the active library path and the MRU list of known library files
/// via <see cref="ISettingsService"/>. See <see cref="ILibraryRegistryService"/> for contract details.
/// </summary>
public sealed class LibraryRegistryService : ILibraryRegistryService {
    private readonly AppSettings _settings;
    private readonly ISettingsService _settingsService;
    private readonly LibraryFileInspector _inspector;
    private readonly ILogger<LibraryRegistryService> _logger;

    public LibraryRegistryService(
        AppSettings settings,
        ISettingsService settingsService,
        ILogger<LibraryRegistryService>? logger = null)
        : this(settings, settingsService, new LibraryFileInspector(), logger) { }

    internal LibraryRegistryService(
        AppSettings settings,
        ISettingsService settingsService,
        LibraryFileInspector inspector,
        ILogger<LibraryRegistryService>? logger = null) {
        _settings = settings;
        _settingsService = settingsService;
        _inspector = inspector;
        _logger = logger ?? NullLogger<LibraryRegistryService>.Instance;
    }

    public string? CurrentLibraryPath => _settings.CurrentLibraryFilePath;

    public IReadOnlyList<string> RecentLibraries => _settings.RecentLibraries;

    public async Task<string?> ResolveStartupLibraryAsync(string legacyDefaultPath, CancellationToken ct = default) {
        var pruned = PruneMissing();
        var discovered = DiscoverLibraries();
        var changed = pruned || discovered;

        var current = _settings.CurrentLibraryFilePath;
        if (current is not null && File.Exists(current)) {
            if (changed)
                await PersistAsync();
            return current;
        }

        // No valid current path — try the legacy single-library default (upgrade scenario).
        var normalizedLegacy = Path.GetFullPath(legacyDefaultPath);
        if (File.Exists(normalizedLegacy)) {
            SetCurrentInternal(normalizedLegacy);
            await PersistAsync();
            return normalizedLegacy;
        }

        // Fall back to the most recently used surviving entry (includes newly discovered libraries).
        var fallback = _settings.RecentLibraries.FirstOrDefault();
        if (fallback is not null) {
            SetCurrentInternal(fallback);
            await PersistAsync();
            return fallback;
        }

        if (changed)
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
    /// Scans the top level of <see cref="LibraryPaths.LibrariesFolder"/> for Folio libraries
    /// that are not already in <see cref="RecentLibraries"/> and appends them without
    /// altering existing MRU ordering. Returns whether any new library was registered.
    /// </summary>
    private bool DiscoverLibraries() {
        if (!LibraryPaths.IsConfigured)
            return false;

        var folder = LibraryPaths.LibrariesFolder;
        if (!Directory.Exists(folder))
            return false;

        var known = new HashSet<string>(_settings.RecentLibraries, StringComparer.OrdinalIgnoreCase);
        var added = false;

        foreach (var candidate in Directory.EnumerateFiles(folder, "*.db", SearchOption.TopDirectoryOnly)
                     .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)) {
            var fullPath = Path.GetFullPath(candidate);
            if (known.Contains(fullPath))
                continue;

            if (!_inspector.IsFolioLibrary(fullPath)) {
                _logger.LogDebug("Skipping non-Folio or incompatible SQLite file '{FilePath}'", fullPath);
                continue;
            }

            _settings.RecentLibraries.Add(fullPath);
            known.Add(fullPath);
            added = true;
            _logger.LogInformation("Discovered library '{FilePath}'", fullPath);
        }

        return added;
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
        var normalizedPath = Path.GetFullPath(path);
        _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, normalizedPath));
        _settings.RecentLibraries.Insert(0, normalizedPath);
        _settings.CurrentLibraryFilePath = normalizedPath;
    }

    private static bool IsSamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private Task PersistAsync() => _settingsService.SaveAsync(_settings);
}
