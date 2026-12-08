// src/Core/IO/FolderPaths.cs

using System.IO;

namespace Folio.Core.IO;

/// <summary>Folder-relation checks shared by the dropbox pipeline and the settings UI.</summary>
public static class FolderPaths {
    /// <summary>
    /// True if <paramref name="child"/> is <paramref name="parent"/> itself or lies inside it.
    /// Compared by full path, case-insensitively (Windows).
    /// </summary>
    public static bool IsInside(string child, string parent) {
        var c = Path.TrimEndingDirectorySeparator(Path.GetFullPath(child));
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));

        return string.Equals(c, p, StringComparison.OrdinalIgnoreCase)
               || c.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True if either folder is the same as, or inside, the other.</summary>
    public static bool Overlap(string a, string b) => IsInside(a, b) || IsInside(b, a);
}
