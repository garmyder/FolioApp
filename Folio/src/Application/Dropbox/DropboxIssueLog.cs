// src/Application/Dropbox/DropboxIssueLog.cs

using Microsoft.Extensions.Logging;

namespace Folio.Application.Dropbox;

/// <summary>
/// Remembers which dropbox problems and pass outcomes were already logged, so a leftover file that
/// fails or is skipped the same way on every poll is logged once (Warning for problems, Debug afterwards).
/// Singleton. Not thread-safe by design: it is used only from the watcher loop (checks and passes run
/// one at a time under ILibraryWorkGate).
/// </summary>
internal sealed class DropboxIssueLog {
    private readonly HashSet<(string Path, string Signature)> _reported = [];
    private (int Scanned, int Added, int Updated, int Skipped, int Failed)? _lastSummary;

    /// <summary>
    /// Warning the first time this problem is seen for this file content;
    /// <see cref="LogLevel.None"/> (do not log) while it persists.
    /// </summary>
    public LogLevel LevelFor(string filePath, string? fileHash, string reason) =>
        _reported.Add((filePath, $"{fileHash}|{reason}")) ? LogLevel.Warning : LogLevel.None;

    /// <summary>Forgets problems of files that left the dropbox, so a file that comes back is reported again.</summary>
    public void Retain(IEnumerable<string> presentPaths) {
        var present = presentPaths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        _reported.RemoveWhere(key => !present.Contains(key.Path));
    }

    /// <summary>
    /// Remembers the pass outcome and returns true when it differs from the previous pass,
    /// so a leftover file that yields the same outcome on every poll is logged only once.
    /// </summary>
    public bool IsNewSummary(int scanned, int added, int updated, int skipped, int failed) {
        var summary = (scanned, added, updated, skipped, failed);
        if (summary == _lastSummary) return false;

        _lastSummary = summary;
        return true;
    }

    /// <summary>Forgets everything; called while the dropbox is empty, so files that come back are logged again.</summary>
    public void Reset() {
        _reported.Clear();
        _lastSummary = null;
    }
}
