// Folio.Formats.Abstractions/IFormatModule.cs

namespace Folio.Formats.Abstractions;

/// <summary>The version of the contract between the host and format modules.</summary>
public static class FormatApi {
    // 1.1 adds the IContentReader capability. 1.2 adds the IFormatConverter capability.
    public static Version Current { get; } = new(1, 0, 0);
}

/// <summary>
/// The entry point of a format module: a group of related formats that share code.
/// Modules need a public parameterless constructor and are never unloaded.
/// </summary>
public interface IFormatModule {
    string Id { get; }
    string Name { get; }
    IReadOnlyList<FormatDescriptor> Formats { get; }

    /// <summary>
    /// Returns the implementation of an optional capability (e.g. <see cref="IMetadataReader"/>), or null when the
    /// module lacks it. New capabilities can be added in later API versions without changing this interface.
    /// </summary>
    T? GetCapability<T>() where T : class;
}
