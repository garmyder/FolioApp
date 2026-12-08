// src/Core/Interfaces/INewAuthorsTracker.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// In-memory set of authors whose book list was changed by an import (books added or removed)
/// since the app started or the library was switched. Drives the "new arrivals" highlight and
/// is never persisted, so every author is back to the default color after a restart.
/// </summary>
public interface INewAuthorsTracker {
    /// <summary>Whether an import changed the author's book list in the current session.</summary>
    bool Contains(long authorId);

    /// <summary>Adds the authors to the highlighted set.</summary>
    void Mark(IEnumerable<long> authorIds);

    /// <summary>Drops all highlights, e.g. when another library becomes active.</summary>
    void Clear();
}
