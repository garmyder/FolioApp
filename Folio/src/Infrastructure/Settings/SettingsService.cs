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
        if (!File.Exists(filePath)) return new AppSettings();

        var root = ParseRoot();
        return root[Section]?.Deserialize<AppSettings>() ?? new AppSettings();
    }

    /// <inheritdoc/>
    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default) {
        await _fileLock.WaitAsync(ct).ConfigureAwait(false);
        try {
            // Re-read to avoid clobbering sections this service does not own.
            var root = File.Exists(filePath) ? ParseRoot() : new JsonObject();
            root[Section] = JsonSerializer.SerializeToNode(settings, JsonOptions);

            await File.WriteAllTextAsync(filePath, root.ToJsonString(JsonOptions), ct).ConfigureAwait(false);
        } finally {
            _fileLock.Release();
        }
    }

    private JsonObject ParseRoot() =>
        JsonNode.Parse(File.ReadAllText(filePath)) as JsonObject ?? new JsonObject();
}
