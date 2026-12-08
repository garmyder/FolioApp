// src/UI/About/FormatModulesSection.cs

using Folio.Formats.Abstractions;

namespace Folio.UI.About;

/// <summary>The format API version and the modules registered in <see cref="IFormatRegistry"/> with their extensions.</summary>
public sealed class FormatModulesSection(IFormatRegistry registry) : IAboutSection {
    public string Title => "Format modules";

    public ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default) {
        List<AboutEntry> entries = [new("Format API", FormatApi.Current.ToString())];

        // The registry maps formats to modules (no module list), so modules are recovered through their formats.
        var modules = registry.Formats
            .Select(format => registry.Find(format.Id))
            .OfType<FormatMatch>()
            .GroupBy(match => match.Module)
            .OrderBy(group => group.Key.Id.ToString())
            .ToList();

        if (modules.Count == 0)
            entries.Add(new("Modules", "None loaded"));

        entries.AddRange(modules.Select(group => new AboutEntry(
            $"{group.Key.Id}",
            $"{AssemblyVersions.Of(group.Key.GetType().Assembly)} ({string.Join(", ", group.SelectMany(match => match.Format.Extensions))})")));

        return ValueTask.FromResult<IReadOnlyList<AboutEntry>>(entries);
    }
}
