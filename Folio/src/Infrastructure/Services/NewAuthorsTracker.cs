// src/Infrastructure/Services/NewAuthorsTracker.cs

using System.Collections.Concurrent;
using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Thread-safe <see cref="INewAuthorsTracker"/>: written from import passes (the dropbox pass runs
/// on a background thread) and read from the UI thread. Register as Singleton.
/// </summary>
internal sealed class NewAuthorsTracker : INewAuthorsTracker {
    private readonly ConcurrentDictionary<long, byte> _ids = new();

    /// <inheritdoc />
    public bool Contains(long authorId) => _ids.ContainsKey(authorId);

    /// <inheritdoc />
    public void Mark(IEnumerable<long> authorIds) {
        foreach (var id in authorIds)
            _ids[id] = 0;
    }

    /// <inheritdoc />
    public void Clear() => _ids.Clear();
}
