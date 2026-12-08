// Folio.Core/Interfaces/IFileHasher.cs

namespace Folio.Core.Interfaces;

public interface IFileHasher {
    /// <summary>Computes SHA-256 hex hash of a file by reading it from disk.</summary>
    Task<string> ComputeHashAsync(string filePath, CancellationToken ct = default);

    /// <summary>Computes SHA-256 hex hash of an already-loaded in-memory buffer (no disk I/O).</summary>
    string ComputeHash(byte[] content);
}
