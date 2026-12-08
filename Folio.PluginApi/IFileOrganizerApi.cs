// Folio.PluginApi/IFileOrganizerApi.cs

namespace Folio.PluginApi;

/// <summary>
/// File system operations for a book's storage location.
/// The host — not the plugin — performs the actual move/rename,
/// keeping the database path and the physical file in sync atomically.
/// </summary>
public interface IFileOrganizerApi {
    Task<string> GetBookFilePathAsync(long bookId, CancellationToken ct = default);

    /// <summary>
    /// Resolves a book's source file to a real on-disk path suitable for external
    /// tools (e.g. a command-line converter). Archive-embedded books are extracted
    /// to a temp file that is deleted when the returned handle is disposed.
    /// </summary>
    Task<ResolvedBookFileHandle> ResolveBookFileAsync(long bookId, CancellationToken ct = default);

    Task RequestRenameAsync(long bookId, string newRelativePath, CancellationToken ct = default);
    /// <summary>
    /// Deletes a book: its physical file (the whole archive for archived books) and then its
    /// database record, including authors left without books. If the file cannot be deleted,
    /// the record is kept and a <see cref="PluginOperationException"/> is thrown.
    /// </summary>
    Task RequestDeleteAsync(long bookId, CancellationToken ct = default);
}
