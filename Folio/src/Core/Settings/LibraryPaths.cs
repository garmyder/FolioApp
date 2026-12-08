// src/Core/Settings/LibraryPaths.cs

using System.IO;

namespace Folio.Core.Settings;

/// <summary>
/// Resolves the fixed on-disk location for library files created via "Create Library" —
/// a single folder next to the executable, regardless of the process's current working
/// directory. Eliminates the "root vs bin\Debug" ambiguity seen with design-time tooling
/// defaults. Libraries opened via "Open Library" from an arbitrary location are unaffected —
/// this only governs where *new* libraries are created.
/// The folder name is the single source of truth from <see cref="AppSettings.DatabaseFolderName"/>,
/// injected once at startup via <see cref="Configure"/>.
/// </summary>
public static class LibraryPaths {
    private static string? _librariesFolderName;

    /// <summary>Sets the libraries folder name from <see cref="AppSettings.DatabaseFolderName"/>. Must be called once at startup, before any other member of this class is used.</summary>
    public static void Configure(string librariesFolderName) {
        if (string.IsNullOrWhiteSpace(librariesFolderName))
            throw new ArgumentException("Libraries folder name cannot be empty.", nameof(librariesFolderName));
        _librariesFolderName = librariesFolderName;
    }

    public static string LibrariesFolder => Path.Combine(AppContext.BaseDirectory, RequireConfigured());

    /// <summary>Builds the full path for a library named <paramref name="libraryName"/>. Does not touch the file system.</summary>
    public static string BuildFilePath(string libraryName) =>
        Path.Combine(LibrariesFolder, $"{libraryName}.db");

    /// <summary>Whether a library with this name already exists in <see cref="LibrariesFolder"/>.</summary>
    public static bool Exists(string libraryName) => File.Exists(BuildFilePath(libraryName));

    private static string RequireConfigured() =>
        _librariesFolderName
        ?? throw new InvalidOperationException($"{nameof(LibraryPaths)}.{nameof(Configure)} must be called before use.");
}
