// Folio.Plugins.Converter/Profiles/ConverterProfile.cs

using Folio.Contracts;
using Folio.Plugins.Converter.Abstractions;

namespace Folio.Plugins.Converter.Profiles;

/// <summary>One route of an external converter with its own command-line arguments.</summary>
public sealed record ProfileRoute(BookFormat From, BookFormat To, string Args = "");

/// <summary>User-editable description of an external CLI converter (persisted in settings).</summary>
public sealed record ConverterProfile {
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public ConverterEngine Engine { get; init; } = ConverterEngine.Process;
    public bool Enabled { get; init; } = true;

    /// <summary>Absolute path or a name resolvable through PATH.</summary>
    public string ExePath { get; init; } = string.Empty;

    public int Priority { get; init; } = 100;
    public int TimeoutSeconds { get; init; } = 300;
    public IReadOnlyList<ProfileRoute> Routes { get; init; } = [];

    /// <summary>Projects the profile routes to the converter contract.</summary>
    public IReadOnlyList<ConversionRoute> ToConversionRoutes() =>
        Routes.Select(r => new ConversionRoute(r.From, r.To)).ToList();
}
