// Folio.Plugins.Converter/Engines/ExecutableLocator.cs

using System.IO;

namespace Folio.Plugins.Converter.Engines;

/// <summary>Resolves an executable by absolute path or by searching PATH.</summary>
public static class ExecutableLocator {
    public static string? Resolve(string exe) {
        if (string.IsNullOrWhiteSpace(exe)) return null;
        if (Path.IsPathRooted(exe)) return File.Exists(exe) ? exe : null;

        string[] names = [exe, exe + ".exe"];
        return Environment.GetEnvironmentVariable("PATH")
            ?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(dir => names.Select(name => Path.Combine(dir, name)))
            .FirstOrDefault(File.Exists);
    }
}
