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
/// (e.g. <c>"Serilog"</c>, managed by <c>IConfiguration</c>) are preserved.
/// Library file paths are stored relative to <see cref="LibraryPaths.LibrariesFolder"/> when
/// possible and hydrated to full paths in memory.
/// </summary>
internal sealed class SettingsService(string filePath) : ISettingsService {
    private const string Section = "AppState";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly JsonDocumentOptions DocumentOptions = new() {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    // Serializes the read-modify-write cycle of concurrent saves.
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    /// <inheritdoc/>
    public AppSettings Load() {
        var settings = File.Exists(filePath)
            ? ParseRoot()[Section]?.Deserialize<AppSettings>(JsonOptions) ?? new AppSettings()
            : new AppSettings();

        // Stored paths are relative to the libraries folder, so configure it before hydration.
        LibraryPaths.Configure(settings.DatabaseFolderName);
        MapPaths(settings, LibraryPaths.ToFullPath);

        return settings;
    }

    /// <inheritdoc/>
    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default) {
        // Snapshot on the caller's thread, before any await.
        var snapshot = CreateSnapshot(settings);

        await _fileLock.WaitAsync(ct).ConfigureAwait(false);
        try {
            var root = File.Exists(filePath) ? ParseRoot() : new JsonObject();
            root[Section] = snapshot;

            // Write to a temporary file first so a failure cannot corrupt the original.
            var tempPath = filePath + ".tmp";
            await File.WriteAllTextAsync(tempPath, root.ToJsonString(JsonOptions), ct).ConfigureAwait(false);
            File.Move(tempPath, filePath, overwrite: true);
        } finally {
            _fileLock.Release();
        }
    }

    /// <summary>Reads the whole settings file as a JSON object.</summary>
    private JsonObject ParseRoot() =>
        JsonNode.Parse(File.ReadAllText(filePath), documentOptions: DocumentOptions) as JsonObject
        ?? new JsonObject();

    /// <summary>
    /// Builds a detached JSON copy of <paramref name="source"/> with portable library paths.
    /// </summary>
    private static JsonNode CreateSnapshot(AppSettings source) {
        var node = JsonSerializer.SerializeToNode(source, JsonOptions)!;
        if (!LibraryPaths.IsConfigured)
            return node;

        var copy = node.Deserialize<AppSettings>(JsonOptions)!;
        MapPaths(copy, LibraryPaths.ToPortablePath);
        return JsonSerializer.SerializeToNode(copy, JsonOptions)!;
    }

    /// <summary>Applies <paramref name="map"/> to every library path in <paramref name="settings"/>.</summary>
    private static void MapPaths(AppSettings settings, Func<string, string> map) {
        settings.CurrentLibraryFilePath = settings.CurrentLibraryFilePath is { } current ? map(current) : null;
        settings.RecentLibraries = MapList(settings.RecentLibraries, map);
        settings.IgnoredLibraries = MapList(settings.IgnoredLibraries, map);
        settings.ImportFolderByLibrary = MapKeys(settings.ImportFolderByLibrary, map);
        settings.DropboxFolderByLibrary = MapKeys(settings.DropboxFolderByLibrary, map);
        settings.AuthorFilterByLibrary = MapKeys(settings.AuthorFilterByLibrary, map);
    }

    /// <summary>Maps the paths and removes case-insensitive duplicates.</summary>
    private static List<string> MapList(IEnumerable<string> source, Func<string, string> map) =>
        source.Select(map).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Maps dictionary keys; the first entry wins when two keys collide.</summary>
    private static Dictionary<string, string> MapKeys(
        Dictionary<string, string> source,
        Func<string, string> map) {
        var result = new Dictionary<string, string>(source.Count, StringComparer.OrdinalIgnoreCase);

        foreach (var (key, value) in source)
            result.TryAdd(map(key), value);

        return result;
    }
}
