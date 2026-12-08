// Folio.Core/Settings/AppPaths.cs

using System.IO;

namespace Folio.Core.Settings;

/// <summary>
/// Resolves file-system locations for application-level (cross-library) data, as opposed to
/// <see cref="LibraryPaths"/> which is scoped to a single library. Data lives next to the
/// executable rather than in the user profile, so it's easy to find, back up, or hand-edit
/// alongside the app itself.
/// </summary>
public static class AppPaths {
    private const string GenreExtensionsFileName = "genre-extensions.json";

    /// <summary>Path to the JSON file storing user-confirmed genre extensions shared across all libraries.</summary>
    public static string GenreExtensionsFile => Path.Combine(AppContext.BaseDirectory, GenreExtensionsFileName);
}
