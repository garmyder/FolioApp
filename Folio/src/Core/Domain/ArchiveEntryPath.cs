// src/Core/Domain/ArchiveEntryPath.cs

namespace Folio.Core.Domain;

/// <summary>
/// Represents a book's stored file path, which may point either at a plain on-disk file
/// or at a single entry inside a zip archive — the "archivePath::entryName" convention
/// used throughout the app (see IBookScanner.ResolveFileAsync).
/// </summary>
internal readonly record struct ArchiveEntryPath(string ArchivePath, string? EntryName) {
    private const string Separator = "::";

    public static ArchiveEntryPath Parse(string rawPath) {
        var separatorIndex = rawPath.IndexOf(Separator, StringComparison.Ordinal);
        return separatorIndex < 0
            ? new ArchiveEntryPath(rawPath, null)
            : new ArchiveEntryPath(rawPath[..separatorIndex], rawPath[(separatorIndex + Separator.Length)..]);
    }

    public bool IsArchived => EntryName is not null;

    public override string ToString() => IsArchived ? $"{ArchivePath}{Separator}{EntryName}" : ArchivePath;
}
