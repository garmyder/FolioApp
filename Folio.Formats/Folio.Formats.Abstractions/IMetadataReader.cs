// Folio.Formats.Abstractions/IMetadataReader.cs

using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Folio.Formats.Abstractions;

/// <summary>Capability: reading the bibliographic data of a book without touching its text.</summary>
public interface IMetadataReader {
    /// <summary>
    /// Reads bibliographic data and the cover only. It must never parse or decompress the book text, because library
    /// import calls it for every file. Implementations must be stateless and thread-safe: import runs in parallel.
    /// </summary>
    /// <param name="content">A readable stream positioned at 0; its ownership stays with the caller.</param>
    /// <param name="fileName">Name or virtual path of the file, used only for format hints.</param>
    Task<FormatMetadata> ReadMetadataAsync(Stream content, string fileName, CancellationToken ct = default);
}
