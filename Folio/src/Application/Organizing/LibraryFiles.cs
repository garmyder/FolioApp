// src/Application/Organizing/LibraryFiles.cs

using System.IO;

namespace Folio.Application.Organizing;

/// <summary>Checks which book files already exist in the library folder.</summary>
internal static class LibraryFiles {
    /// <summary>
    /// True if a book already occupies the logical <paramref name="relativePath"/> (e.g. <c>Author\Title.fb2</c>):
    /// as a plain file, as its single-entry archive <c>Title.fb2.zip</c>, or as an older-style
    /// archive <c>Title.zip</c>. The last check can report a false collision for books with the same
    /// base name in another format; erring on the safe side is intended.
    /// </summary>
    public static bool Exists(string libraryRoot, string relativePath) {
        var fullPath = Path.Combine(libraryRoot, relativePath);

        return File.Exists(fullPath)
               || File.Exists(fullPath + ".zip")
               || File.Exists(Path.ChangeExtension(fullPath, ".zip"));
    }
}
