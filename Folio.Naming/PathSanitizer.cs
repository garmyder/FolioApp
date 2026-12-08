// Folio.Naming/PathSanitizer.cs

namespace Folio.Naming;

/// <summary>
/// Sanitizes relative file-system paths and individual path segments: removes invalid
/// file-name characters and trims stray joiner characters left behind by placeholders
/// that resolved to an empty value.
/// </summary>
public static class PathSanitizer {
    private static readonly char[] JoinerChars = ['_', '-', ' '];

    public static string SanitizeRelativePath(string relative) {
        var invalidChars = Path.GetInvalidFileNameChars();

        var segments = relative
            .Split(['\\', '/'])
            .Select(s => s.Trim().Trim(JoinerChars))
            .Where(s => s.Length > 0)
            .Select(s => SanitizeSegment(s, invalidChars))
            .ToArray();

        return Path.Combine(segments);
    }

    /// <summary>
    /// Sanitizes a single path segment in isolation (no path separators expected).
    /// </summary>
    public static string SanitizeSegment(string segment) =>
        SanitizeSegment(segment, Path.GetInvalidFileNameChars());

    private static string SanitizeSegment(string segment, char[] invalidChars) =>
        new(segment.Select(c => invalidChars.Contains(c) ? '_' : c).ToArray());
}
