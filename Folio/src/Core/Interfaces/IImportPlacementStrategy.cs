// src/Core/Interfaces/IImportPlacementStrategy.cs

using Folio.Core.Domain;

namespace Folio.Core.Interfaces;

/// <summary>
/// Decides where an incoming book file is stored inside the library folder.
/// Strategy seam: the dropbox import depends only on this contract, so the source of the
/// naming rules can change without touching the import pipeline.
/// </summary>
public interface IImportPlacementStrategy {
    /// <summary>
    /// Resolves the destination of an incoming book. Throws <see cref="InvalidOperationException"/>
    /// with a user-readable reason when the book cannot be placed; it then stays where it is.
    /// </summary>
    /// <param name="metadata">Metadata parsed from the incoming file.</param>
    /// <param name="sourceFileName">Original file (or archive entry) name including extension.</param>
    /// <param name="libraryFolder">Root folder of the library, used to detect name collisions.</param>
    Task<ImportPlacement> ResolveAsync(
        BookMetadata metadata, string sourceFileName, string libraryFolder, CancellationToken ct = default);
}

/// <summary>Destination of an incoming book, relative to the library folder.</summary>
/// <param name="RelativeFolder">Sub-folder path; empty means the library folder itself.</param>
/// <param name="FileName">
/// Book file name including extension. It is also the archive entry name; the archive is named
/// <c>FileName + ".zip"</c>.
/// </param>
public readonly record struct ImportPlacement(string RelativeFolder, string FileName);
