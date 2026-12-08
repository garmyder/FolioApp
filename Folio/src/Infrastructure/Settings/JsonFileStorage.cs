// src/Infrastructure/Settings/JsonFileStorage.cs

using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace Folio.Infrastructure.Settings;

/// <summary>
/// Shared JSON file I/O for the app's user-data stores: readable non-ASCII text and crash-safe writes.
/// </summary>
internal static class JsonFileStorage {
    // UnicodeRanges.All keeps non-ASCII text (e.g. Cyrillic) readable instead of \uXXXX escapes.
    private static readonly JsonSerializerOptions Options = new() {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    /// <summary>Reads the file as <typeparamref name="T"/>; returns null when the file does not exist.</summary>
    public static async Task<T?> ReadAsync<T>(string path, CancellationToken ct) where T : class {
        if (!File.Exists(path))
            return null;

        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, Options, ct);
    }

    /// <summary>
    /// Writes next to the target and swaps the result in: a crash never leaves a truncated file.
    /// </summary>
    public static async Task WriteAsync<T>(string path, T value, CancellationToken ct) {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        var tempPath = path + ".tmp";
        await using (var stream = File.Create(tempPath))
            await JsonSerializer.SerializeAsync(stream, value, Options, ct);

        File.Move(tempPath, path, overwrite: true);
    }
}
