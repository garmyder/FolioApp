// Folio.Formats.Abstractions/IContentReader.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Abstractions;

/// <summary>
/// Capability: reads the full text content of a book into the format-independent <see cref="BookContent"/>
/// (unlike <see cref="IMetadataReader"/>, which never touches the text). Implementations are stateless and thread-safe.
/// </summary>
public interface IContentReader {
    /// <summary>
    /// Reads the book completely. The returned content must not depend on the stream or on the file afterwards,
    /// because the host may release both (e.g. a temporary file extracted from an archive) right after this call.
    /// </summary>
    Task<BookContent> ReadContentAsync(Stream content, string fileName, CancellationToken ct = default);
}
