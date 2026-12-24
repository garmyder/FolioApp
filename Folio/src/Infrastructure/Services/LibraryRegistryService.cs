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
        var changed = PruneMissing();
        changed |= DiscoverLibraries();

        var current = _settings.CurrentLibraryFilePath;
        if (current is not null && File.Exists(current)) {
            if (changed)
                await PersistAsync();
            return current;
        }

        var legacy = Path.GetFullPath(legacyDefaultPath, AppContext.BaseDirectory);
        var fallback = File.Exists(legacy) && !IsIgnored(legacy)
            ? legacy
            : _settings.RecentLibraries.FirstOrDefault(File.Exists);

        if (fallback is not null) {
            SetCurrentInternal(fallback);
            changed = true;
        } else if (current is not null) {
            _settings.CurrentLibraryFilePath = null;
            changed = true;
        }

        if (changed)
            await PersistAsync();

        return fallback;
    }

    public async Task SetCurrentLibraryAsync(string path, CancellationToken ct = default) {
        SetCurrentInternal(path);
        await PersistAsync();
    }

    public async Task ForgetAsync(string path, CancellationToken ct = default) {
        var fullPath = Path.GetFullPath(path);
        var changed = _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, fullPath)) > 0;
        changed |= RemoveFolderEntries(fullPath);

        if (IsSamePath(_settings.CurrentLibraryFilePath, fullPath)) {
            _settings.CurrentLibraryFilePath = null;
            changed = true;
        }

        if (!IsIgnored(fullPath)) {
            _settings.IgnoredLibraries.Add(fullPath);
            changed = true;
        }

        if (changed)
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

        var known = new HashSet<string>( _settings.RecentLibraries.Concat(_settings.IgnoredLibraries), StringComparer.OrdinalIgnoreCase);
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
    /// Removes entries whose files are missing while their drive or share is still reachable.
    /// </summary>
    private bool PruneMissing() {
        var missing = _settings.RecentLibraries
            .Where(p => !File.Exists(p) && Directory.Exists(Path.GetPathRoot(p)))
            .ToList();

        foreach (var path in missing) {
            _settings.RecentLibraries.Remove(path);
            RemoveFolderEntries(path);
        }

        return missing.Count > 0;
    }

    /// <summary>Whether the user has explicitly removed this library from the list.</summary>
    private bool IsIgnored(string path) =>
        _settings.IgnoredLibraries.Contains(path, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Removes the per-library folder entries (import and dropbox) keyed by <paramref name="path"/>.
    /// Returns whether anything was removed.
    /// </summary>
    private bool RemoveFolderEntries(string path) {
        // Non-short-circuit on purpose: both dictionaries must be cleaned.
        var importRemoved = _settings.ImportFolderByLibrary.Remove(path);
        var dropboxRemoved = _settings.DropboxFolderByLibrary.Remove(path);
        var filterRemoved = _settings.AuthorFilterByLibrary.Remove(path);
        return importRemoved || dropboxRemoved || filterRemoved;
    }

    /// <summary>Moves <paramref name="path"/> to the front of the MRU list and marks it current.</summary>
    private void SetCurrentInternal(string path) {
        var normalizedPath = Path.GetFullPath(path);
        _settings.IgnoredLibraries.RemoveAll(p => IsSamePath(p, normalizedPath));
        _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, normalizedPath));
        _settings.RecentLibraries.Insert(0, normalizedPath);
        _settings.CurrentLibraryFilePath = normalizedPath;
    }

    private static bool IsSamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private Task PersistAsync() => _settingsService.SaveAsync(_settings);

    // src/Infrastructure/Services/LibraryRegistryService.cs

    public async Task RenameCurrentAsync(string newPath, CancellationToken ct = default) {
        var oldPath = _settings.CurrentLibraryFilePath
                      ?? throw new InvalidOperationException("There is no active library to rename.");

        _settings.RecentLibraries.RemoveAll(p => IsSamePath(p, oldPath));
        SetCurrentInternal(newPath);
        MoveFolderEntries(oldPath, _settings.CurrentLibraryFilePath!);

        await PersistAsync();
    }

    /// <summary>Re-keys the per-library entries (import, dropbox, authors filter) to the new library path.</summary>
    private void MoveFolderEntries(string oldPath, string newPath) {
        MoveEntry(_settings.ImportFolderByLibrary, oldPath, newPath);
        MoveEntry(_settings.DropboxFolderByLibrary, oldPath, newPath);
        MoveEntry(_settings.AuthorFilterByLibrary, oldPath, newPath);
    }

    /// <summary>Moves a value to a new key; without a source value, drops any stale entry of the new key.</summary>
    private static void MoveEntry(Dictionary<string, string> map, string oldKey, string newKey) {
        if (map.Remove(oldKey, out var value))
            map[newKey] = value;
        else
            map.Remove(newKey);
    }
}
