// src/Core/Interfaces/ILibraryWorkGate.cs

namespace Folio.Core.Interfaces;

/// <summary>
/// Serializes work that writes to the active library (manual import, dropbox import,
/// library switch), so these operations never overlap: SQLite allows a single writer,
/// and a switch must not repoint the connection under a running operation.
/// </summary>
public interface ILibraryWorkGate {
    /// <summary>Waits until the gate is free and acquires it. Dispose the result to release.</summary>
    Task<IDisposable> EnterAsync(CancellationToken ct = default);

    /// <summary>Acquires the gate only if it is free right now; returns <c>null</c> when busy.</summary>
    IDisposable? TryEnter();
}
