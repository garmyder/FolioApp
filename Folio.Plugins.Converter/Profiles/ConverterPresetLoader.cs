// Folio.Plugins.Converter/Profiles/ConverterPresetLoader.cs

using System.Text.Json;
using System.Text.Json.Serialization;
using Folio.Contracts;
using Folio.Formats.Abstractions;
using Folio.PluginApi;
using Folio.Plugins.Converter.Extensions;

namespace Folio.Plugins.Converter.Profiles;

/// <summary>Loads the built-in converter catalog from the embedded JSON resource.</summary>
public static class ConverterPresetLoader {
    private const string ResourceName = "converter-presets.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Routes sharing the same arguments; expands to the cross product of From and To.</summary>
    private sealed record RouteGroup(BookFormat[] From, BookFormat[] To, string Args = "");

    private sealed record PresetDto(
        string Id,
        string DisplayName,
        ConverterEngine Engine = ConverterEngine.Process,
        string ExePath = "",
        int Priority = 100,
        int TimeoutSeconds = 300,
        RouteGroup[]? Routes = null);

    /// <summary>
    /// Returns the catalog profiles in file order (the order is the priority tie-breaker).
    /// The routes of the native profile are taken from the format modules, so they never go stale.
    /// </summary>
    public static IReadOnlyList<ConverterProfile> Load(IFormatApi formats) {
        using var stream = typeof(ConverterPresetLoader).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");

        return JsonSerializer.Deserialize<PresetDto[]>(stream, JsonOptions)!
            .Select(dto => ToProfile(dto, formats))
            .ToList();
    }

    private static ConverterProfile ToProfile(PresetDto dto, IFormatApi formats) => new() {
        Id = dto.Id,
        DisplayName = dto.DisplayName,
        Engine = dto.Engine,
        ExePath = dto.ExePath,
        Priority = dto.Priority,
        TimeoutSeconds = dto.TimeoutSeconds,
        Routes = dto.Engine == ConverterEngine.Native ? NativeRoutes(formats) : ExpandGroups(dto.Routes)
    };

    private static List<ProfileRoute> ExpandGroups(RouteGroup[]? groups) =>
        (groups ?? [])
        .SelectMany(group => group.From.SelectMany(src => group.To
            .Where(dst => dst != src)
            .Select(dst => new ProfileRoute(src, dst, group.Args))))
        .ToList();

    // Formats that the plugin API does not know cannot be offered in the plugin, so such routes are skipped.
    private static List<ProfileRoute> NativeRoutes(IFormatApi formats) =>
        formats.ConversionRoutes
            .Select(ToProfileRoute)
            .OfType<ProfileRoute>()
            .ToList();

    private static ProfileRoute? ToProfileRoute(ConversionRoute route) =>
        route.From.ToBookFormat() is { } src && route.To.ToBookFormat() is { } dst
            ? new ProfileRoute(src, dst)
            : null;
}
