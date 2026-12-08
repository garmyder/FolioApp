// Folio.Plugins.Opds/OpdsPresetLoader.cs

using System.Text.Json;

namespace Folio.Plugins.Opds;

/// <summary>Loads the built-in catalog list from the embedded JSON resource.</summary>
public static class OpdsPresetLoader {
    private const string ResourceName = "opds-presets.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record PresetDto(string Id, string Name, string Url);

    /// <summary>Returns the preset catalogs in file order; ids are stable so they survive until the first save.</summary>
    public static IReadOnlyList<OpdsServer> Load() {
        using var stream = typeof(OpdsPresetLoader).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");

        return JsonSerializer.Deserialize<PresetDto[]>(stream, JsonOptions)!
            .Select(dto => new OpdsServer { Id = dto.Id, Name = dto.Name, Url = dto.Url })
            .ToList();
    }
}
