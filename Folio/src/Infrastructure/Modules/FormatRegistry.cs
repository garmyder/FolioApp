// Folio.Formats.Abstractions/FormatRegistry.cs

using Folio.Formats.Abstractions;

namespace Folio.Infrastructure.Modules;

/// <summary>Thread-safe registry: registration (at startup) swaps an immutable snapshot, so lookups never lock.</summary>
public sealed class FormatRegistry : IFormatRegistry {
    private readonly object _gate = new();
    private volatile Snapshot _snapshot = Snapshot.Empty;

    public IReadOnlyCollection<FormatDescriptor> Formats =>
        _snapshot.ById.Values.Select(match => match.Format).ToList();

    public IReadOnlySet<string> SupportedExtensions => _snapshot.Extensions;

    public void Register(IFormatModule module) {
        lock (_gate) {
            // Work on copies: a conflict in the middle of a module leaves the registry untouched.
            var byId = new Dictionary<FormatId, FormatMatch>(_snapshot.ById);
            var byExtension = _snapshot.ByExtension.ToDictionary(
                entry => entry.Extension, entry => entry.Match, StringComparer.OrdinalIgnoreCase);

            foreach (var format in module.Formats) {
                var match = new FormatMatch(format, module);
                if (!byId.TryAdd(format.Id, match))
                    throw new InvalidOperationException(
                        $"Format '{format.Id}' is already registered by module '{byId[format.Id].Module.Id}'.");

                foreach (var extension in format.Extensions.Select(NormalizeExtension)) {
                    if (!byExtension.TryAdd(extension, match))
                        throw new InvalidOperationException(
                            $"Extension '{extension}' is already handled by format '{byExtension[extension].Format.Id}'.");
                }
            }

            _snapshot = Snapshot.Create(byId, byExtension);
        }
    }

    public FormatMatch? Match(string fileName) {
        foreach (var (extension, match) in _snapshot.ByExtension) {
            if (fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return match;
        }

        return null;
    }

    public FormatMatch? Find(FormatId id) => _snapshot.ById.GetValueOrDefault(id);

    private static string NormalizeExtension(string extension) {
        var normalized = extension.Trim().ToLowerInvariant();
        if (normalized.Length == 0)
            throw new ArgumentException("A format extension cannot be empty.");

        return normalized.StartsWith('.') ? normalized : "." + normalized;
    }

    private sealed record Snapshot(
        IReadOnlyDictionary<FormatId, FormatMatch> ById,
        IReadOnlyList<(string Extension, FormatMatch Match)> ByExtension,
        IReadOnlySet<string> Extensions) {
        public static Snapshot Empty { get; } = new(new Dictionary<FormatId, FormatMatch>(), [], new HashSet<string>());

        // Extensions are ordered longest first, so ".kepub.epub" is tried before ".epub".
        public static Snapshot Create(Dictionary<FormatId, FormatMatch> byId, Dictionary<string, FormatMatch> byExtension) =>
            new(byId,
                byExtension.OrderByDescending(entry => entry.Key.Length).Select(entry => (entry.Key, entry.Value)).ToList(),
                new HashSet<string>(byExtension.Keys, StringComparer.OrdinalIgnoreCase));
    }
}
