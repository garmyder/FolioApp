// src/Core/Interfaces/IDropboxActivityReporter.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Surfaces dropbox activity to the user (status bar, library refresh).
/// Called from a background thread; implementations marshal to the UI themselves.
/// </summary>
public interface IDropboxActivityReporter {
    /// <summary>A pass started: scanning the dropbox folder.</summary>
    void PassStarted();

    /// <summary>One more file of the current pass has been handled.</summary>
    void PassProgress(DropboxProgress progress);

    /// <summary>The pass finished; the report counts added, skipped (duplicate) and failed files.</summary>
    void PassCompleted(IImportReport report);

    /// <summary>The pass aborted with an error; files imported before it are already in the library.</summary>
    void PassFailed(string message);
}
