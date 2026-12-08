// Folio.Formats.Abstractions/IFormatRegistry.cs

namespace Folio.Formats.Abstractions;

/// <summary>A format together with the module that handles it.</summary>
public sealed record FormatMatch(FormatDescriptor Format, IFormatModule Module);

/// <summary>The registry of formats provided by modules; the single source of truth for supported extensions.</summary>
public interface IFormatRegistry {
    IReadOnlyCollection<FormatDescriptor> Formats { get; }

    /// <summary>Every registered extension (lowercase, with a dot).</summary>
    IReadOnlySet<string> SupportedExtensions { get; }

    /// <summary>Registers all formats of a module atomically; throws when an id or an extension is already taken.</summary>
    void Register(IFormatModule module);

    /// <summary>Finds the format by the file name or virtual path; the longest matching extension wins.</summary>
    FormatMatch? Match(string fileName);

    FormatMatch? Find(FormatId id);

    T? GetCapability<T>(FormatId id) where T : class => Find(id)?.Module.GetCapability<T>();
}
