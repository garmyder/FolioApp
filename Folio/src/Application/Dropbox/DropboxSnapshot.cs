// src/Application/Dropbox/DropboxSnapshot.cs

using System.IO;

namespace Folio.Application.Dropbox;

/// <summary>
/// Cheap fingerprint of the dropbox content (paths, sizes, write times). Equal snapshots on two
/// consecutive checks mean nothing is being copied into the folder right now.
/// </summary>
internal readonly record struct DropboxSnapshot(int FileCount, int Fingerprint) {
    public static DropboxSnapshot Take(string folder) {
        var count = 0;
        var fingerprint = 0;

        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories)) {
            count++;

            // Summed, so the result does not depend on enumeration order.
            fingerprint = unchecked(fingerprint + HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(file.FullName),
                file.Length,
                file.LastWriteTimeUtc.Ticks));
        }

        return new DropboxSnapshot(count, fingerprint);
    }
}
