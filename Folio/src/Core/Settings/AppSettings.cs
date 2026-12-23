// src/Core/Settings/AppSettings.cs

namespace Folio.Core.Settings;

/// <summary>
/// Application-wide settings singleton.
/// Persisted in the <c>"AppState"</c> section of <c>appsettings.json</c>
/// via <see cref="Interfaces.ISettingsService"/> — independently of
/// <c>IConfiguration</c>, which owns only the <c>"Serilog"</c> section.
/// </summary>
public sealed class AppSettings {
    /// <summary>UI language code (ISO 639-1). Default is English.</summary>
    public string LanguageCode { get; set; } = "en";

    /// <summary>
    /// Import source folder for each known library, keyed by the library's <c>.db</c> file path.
    /// A library path and its import folder form a single unit: removing the key removes both —
    /// callers must delete the entry here whenever a library file is deleted (see
    /// <c>ILibraryRegistryService</c>).
    /// </summary>
    public Dictionary<string, string> ImportFolderByLibrary { get; set; } = new();

    /// <summary>
    /// Full path to the currently active library (.db) file.
    /// <c>null</c> on first run after upgrading from a single-library version —
    /// resolved by <c>ILibraryRegistryService</c> with a fallback to the legacy default path.
    /// </summary>
    public string? CurrentLibraryFilePath { get; set; }

    /// <summary>
    /// Ignored libraries
    /// </summary>
    public List<string> IgnoredLibraries { get; set; } = [];

    /// <summary>
    /// Known library (.db) files, most-recently-used first.
    /// Pruned at startup by <c>ILibraryRegistryService</c> — entries pointing
    /// to missing files are dropped and the change is persisted.
    /// </summary>
    public List<string> RecentLibraries { get; set; } = new();

    /// <summary>
    /// Folder name (relative to the executable) where new libraries are created via
    /// "Create Library". See <see cref="LibraryPaths"/>. Default is "data".
    /// </summary>
    public string DatabaseFolderName { get; set; } = "data";

    /// <summary>Persisted window geometry and per-tab splitter positions.</summary>
    public WindowLayoutSettings WindowLayout { get; set; } = new();

    /// <summary>
    /// Dropbox (auto-import) source folder for each known library, keyed by the library's
    /// <c>.db</c> file path, like <see cref="ImportFolderByLibrary"/>. A missing or blank entry
    /// means the dropbox is disabled for that library. The folder must live outside the library folder.
    /// Callers must delete the entry here whenever a library file is deleted.
    /// </summary>
    public Dictionary<string, string> DropboxFolderByLibrary { get; set; } = new();

    /// <summary>
    /// Authors text filter for each known library, keyed by the library's <c>.db</c> file path.
    /// A missing entry means no filter.
    /// </summary>
    public Dictionary<string, string> AuthorFilterByLibrary { get; set; } = new();

    /// <summary>Interval between dropbox folder checks, in seconds. Default is 30.</summary>
    public int DropboxPollIntervalSeconds { get; set; } = 30;

    /// <summary>
    /// Allowed range of <see cref="DropboxPollIntervalSeconds"/>; the settings UI and the watcher
    /// both clamp to it.
    /// </summary>
    public const int MinDropboxPollIntervalSeconds = 5;
    public const int MaxDropboxPollIntervalSeconds = 3600;
}
