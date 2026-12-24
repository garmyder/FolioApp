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

    /// <summary>Whether <see cref="Configure"/> has been called for the current process.</summary>
    public static bool IsConfigured => _librariesFolderName is not null;

    /// <summary>
    /// Builds the full path for a library named <paramref name="libraryName"/> in <paramref name="folder"/>
    /// (<see cref="LibrariesFolder"/> by default). Does not touch the file system.
    /// </summary>
    public static string BuildFilePath(string libraryName, string? folder = null) =>
        Path.Combine(folder ?? LibrariesFolder, $"{libraryName}.db");

    /// <summary>Whether a library with this name already exists in <see cref="LibrariesFolder"/>.</summary>
    public static bool Exists(string libraryName) => File.Exists(BuildFilePath(libraryName));

    private static string RequireConfigured() =>
        _librariesFolderName
        ?? throw new InvalidOperationException($"{nameof(LibraryPaths)}.{nameof(Configure)} must be called before use.");

    /// <summary>
    /// Converts a full library file path into a path relative to <see cref="LibrariesFolder"/>
    /// when possible, falling back to a normalized full path for external libraries.
    /// </summary>
    public static string ToPortablePath(string path) {
        var fullPath = Path.GetFullPath(path);
        var root = Path.GetFullPath(LibrariesFolder);

        // Ensure trailing separator so "/app/data_extra/a.db" is not mistaken for "/app/data".
        var rootWithSep = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
            return fullPath;

        var relative = Path.GetRelativePath(root, fullPath);
        return relative.Replace(Path.DirectorySeparatorChar, '/');
    }

    /// <summary>
    /// Resolves a persisted library path (relative to <see cref="LibrariesFolder"/> or absolute)
    /// to a normalized full path.
    /// </summary>
    public static string ToFullPath(string path) {
        if (Path.IsPathRooted(path))
            return Path.GetFullPath(path);

        return Path.GetFullPath(Path.Combine(LibrariesFolder, path));
    }
}
