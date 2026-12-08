// src/UI/About/AppInfoSection.cs

using System.IO;
using System.Reflection;

namespace Folio.UI.About;

/// <summary>Application identity: version, build date, author and copyright.</summary>
public sealed class AppInfoSection : IAboutSection {
    private static readonly Assembly AppAssembly = typeof(AppInfoSection).Assembly;

    public string Title => "Application";

    public ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default) =>
        ValueTask.FromResult<IReadOnlyList<AboutEntry>>([
            new("Version", AssemblyVersions.Of(AppAssembly)),
            new("Build date", GetBuildDate()),
            new("Author", GetAttribute<AssemblyCompanyAttribute>(a => a.Company)),
            new("Copyright", GetAttribute<AssemblyCopyrightAttribute>(a => a.Copyright))
        ]);

    /// <summary>The executable's timestamp is used as the build date (works for single-file publish too).</summary>
    private static string GetBuildDate() =>
        Environment.ProcessPath is { } path
            ? File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm")
            : "n/a";

    private static string GetAttribute<T>(Func<T, string?> selector) where T : Attribute =>
        AppAssembly.GetCustomAttribute<T>() is { } attribute && selector(attribute) is { Length: > 0 } value
            ? value
            : "n/a";
}
