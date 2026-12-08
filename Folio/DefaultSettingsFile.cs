// DefaultSettingsFile.cs

using System.IO;

namespace Folio;

/// <summary>
/// Creates the settings file from the embedded default template on the first run, so the user
/// gets an editable file that already holds the logging settings.
/// </summary>
internal static class DefaultSettingsFile {
    private const string ResourceName = "appsettings.default.json";

    /// <summary>
    /// Writes the template to <paramref name="settingsPath"/> unless the file already exists.
    /// I/O failures are swallowed: logging is not configured yet, and a read-only folder must not
    /// block startup — the app then simply runs without the file.
    /// A missing embedded resource is a build misconfiguration and fails loudly.
    /// </summary>
    public static void EnsureExists(string settingsPath) {
        if (File.Exists(settingsPath)) return;

        using var template = typeof(DefaultSettingsFile).Assembly.GetManifestResourceStream(ResourceName)
                             ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' not found.");

        try {
            // CreateNew: never overwrites a file that appeared in the meantime (e.g. another instance).
            using var file = new FileStream(settingsPath, FileMode.CreateNew, FileAccess.Write);
            template.CopyTo(file);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Intentionally ignored — see the method summary.
        }
    }
}
