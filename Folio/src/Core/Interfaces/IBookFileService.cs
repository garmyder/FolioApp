// src/Core/Interfaces/IBookFileService.cs

using System.IO;

namespace Folio.Core.Interfaces;

/// <summary>
/// Handles filesystem operations for physical book archives.
/// <para>
/// Book <c>FilePath</c> values use the Calibre-style format
/// <c>{absolute path to zip}::{entry name inside the zip}</c>,
/// e.g. <c>D:\Library\Author\Book.zip::Book.fb2</c>.
/// </para>
/// </summary>
public interface IBookFileService {
    /// <summary>
    /// Deletes the file behind <paramref name="filePath"/>: the zip archive for archived books,
    /// the plain file otherwise. Silently ignores missing files so that a filesystem
    /// issue never prevents the database record from being removed.
    /// </summary>
    Task DeleteArchiveAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// Copies a book into a new single-entry zip archive inside <paramref name="targetFolder"/>:
    /// the archive is named <c>{fileName}.zip</c> and its only entry is <paramref name="fileName"/>.
    /// The source — a plain file or an archive entry (<c>{zip path}::{entry name}</c>) — is left untouched,
    /// so the caller removes it only after its own change is committed; to undo, delete the result via
    /// <see cref="DeleteArchiveAsync"/>. Never overwrites: throws <see cref="IOException"/> if the archive
    /// name is already taken.
    /// </summary>
    /// <param name="sourceStoredPath">Stored path of the source book.</param>
    /// <param name="targetFolder">Folder to create the archive in (created if missing).</param>
    /// <param name="fileName">Book file name with extension, without folders.</param>
    /// <returns>The new stored path in the <c>{zip path}::{entry name}</c> format.</returns>
    Task<string> StoreAsArchiveAsync(
        string sourceStoredPath, string targetFolder, string fileName, CancellationToken ct = default);


    /// <summary>
    /// Moves the physical file behind <paramref name="storedPath"/> (the whole archive for
    /// archived books) into <paramref name="targetFolder"/>, keeping its file name.
    /// Never overwrites: throws <see cref="IOException"/> if the folder already contains a
    /// file with that name.
    /// </summary>
    /// <returns>The new stored path, in the same format as <paramref name="storedPath"/>.</returns>
    Task<string> MoveToFolderAsync(string storedPath, string targetFolder, CancellationToken ct = default);

    /// <summary>
    /// Removes empty sub-folders of <paramref name="folder"/> bottom-up, then the folder itself
    /// if it ended up empty. Folders that still contain any file are left untouched.
    /// Best-effort: filesystem errors are logged and never thrown.
    /// </summary>
    Task DeleteEmptyFolderTreeAsync(string folder, CancellationToken ct = default);

    /// <summary>
    /// Removes <paramref name="folder"/> if it is empty, then each empty parent in turn, stopping at the
    /// first folder that still has content. <paramref name="stopFolder"/> (the library root) and anything
    /// outside it are never removed. Best-effort: filesystem errors are logged and never thrown.
    /// </summary>
    Task DeleteEmptyParentFoldersAsync(string folder, string stopFolder, CancellationToken ct = default);
}
