// src/Core/Interfaces/IMetadataParser.cs

using System.IO;
using Folio.Core.Domain;

namespace Folio.Core.Interfaces;

public interface IMetadataParser {
    /// <summary>Returns true if this parser handles the given file extension (e.g. ".fb2").</summary>
    bool CanParse(string extension);

    /// <summary>
    /// Parses book metadata from an already-loaded content stream (position 0),
    /// avoiding a second disk read for hashing/parsing the same file.
    /// <paramref name="filePath"/> is used only for naming fallbacks and format
    /// hints — it is never read from directly, and may be a virtual archive path.
    /// </summary>
    Task<BookMetadata> ParseAsync(string filePath, Stream content, CancellationToken ct = default);
}
