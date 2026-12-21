// src/Infrastructure/Settings/SettingsService.cs

using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Folio.Core.Interfaces;
using Folio.Core.Settings;

namespace Folio.Infrastructure.Settings;

/// <summary>
/// File-based <see cref="ISettingsService"/> implementation.
/// Reads/writes only the <c>"AppState"</c> JSON node so that sibling sections
/// (e.g. <c>"Serilog"</c>, managed by <c>IConfiguration</c>) are never overwritten.
/// Library file paths are stored relative to <see cref="LibraryPaths.LibrariesFolder"/> when
/// possible and hydrated to full paths in memory.
/// </summary>
internal sealed class SettingsService(string filePath) : ISettingsService {
    private const string Section = "AppState";

    private static readonly JsonSerializerOptions JsonOptions =
        new() { WriteIndented = true };

    // Guards the read-modify-write cycle in SaveAsync — without it, two concurrent
    // saves (e.g. a library switch and a column-width autosave) can interleave their
    // reads and writes, silently dropping whichever change was written first.
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    /// <inheritdoc/>
    public AppSettings Load() {
        var settings = File.Exists(filePath)
            ? ParseRoot()[Section]?.Deserialize<AppSettings>() ?? new AppSettings()
            : new AppSettings();

        // Stored paths are relative to the libraries folder, so configure it before hydration.
        LibraryPaths.Configure(settings.DatabaseFolderName);
        HydratePaths(settings);

        return settings;
    }

    /// <inheritdoc/>
    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default) {
        await _fileLock.WaitAsync(ct).ConfigureAwait(false);
        try {
            var payload = LibraryPaths.IsConfigured
                ? CloneForPersistence(settings)
                : settings;

            // Re-read to avoid clobbering sections this service does not own.
            var root = File.Exists(filePath) ? ParseRoot() : new JsonObject();
            root[Section] = JsonSerializer.SerializeToNode(payload, JsonOptions);

            await File.WriteAllTextAsync(filePath, root.ToJsonString(JsonOptions), ct).ConfigureAwait(false);
        } finally {
            _fileLock.Release();
        }
    }

    private JsonObject ParseRoot() =>
        JsonNode.Parse(File.ReadAllText(filePath)) as JsonObject ?? new JsonObject();

    /// <summary>
    /// Converts persisted library paths (relative or legacy absolute) into normalized full paths
    /// for in-memory consumers.
    /// </summary>
    private static void HydratePaths(AppSettings settings) {
        settings.CurrentLibraryFilePath = settings.CurrentLibraryFilePath is { } current
            ? LibraryPaths.ToFullPath(current)
            : null;

        settings.RecentLibraries = settings.RecentLibraries
            .Select(LibraryPaths.ToFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        settings.ImportFolderByLibrary = RekeyDictionary(
            settings.ImportFolderByLibrary, LibraryPaths.ToFullPath);

        settings.DropboxFolderByLibrary = RekeyDictionary(
            settings.DropboxFolderByLibrary, LibraryPaths.ToFullPath);
    }

    /// <summary>
    /// Creates a copy of <paramref name="source"/> with library paths converted to portable
    /// (relative to <see cref="LibraryPaths.LibrariesFolder"/> when inside it) forms, leaving
    /// the in-memory instance untouched.
    /// </summary>
    private static AppSettings CloneForPersistence(AppSettings source) => new() {
        LanguageCode = source.LanguageCode,
        DatabaseFolderName = source.DatabaseFolderName,
        WindowLayout = source.WindowLayout,
        DropboxPollIntervalSeconds = source.DropboxPollIntervalSeconds,
        CurrentLibraryFilePath = source.CurrentLibraryFilePath is { } current
            ? LibraryPaths.ToPortablePath(current)
            : null,
        RecentLibraries = source.RecentLibraries
            .Select(LibraryPaths.ToPortablePath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList(),
        ImportFolderByLibrary = RekeyDictionary(
            source.ImportFolderByLibrary, LibraryPaths.ToPortablePath),
        DropboxFolderByLibrary = RekeyDictionary(
            source.DropboxFolderByLibrary, LibraryPaths.ToPortablePath)
    };

    private static Dictionary<string, string> RekeyDictionary(
        Dictionary<string, string> source,
        Func<string, string> keyTransform) {
        var result = new Dictionary<string, string>(source.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in source) {
            var mappedKey = keyTransform(key);
            // Keep the first entry if two legacy keys normalize to the same library path.
            result.TryAdd(mappedKey, value);
        }

        return result;
    }
}
