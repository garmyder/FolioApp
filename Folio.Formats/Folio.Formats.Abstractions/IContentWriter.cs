// Folio.Formats.Abstractions/IContentWriter.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Abstractions;

/// <summary>
/// Capability: writes a format-independent book (<see cref="FormatMetadata"/> plus <see cref="BookContent"/>)
/// as a file of the module's own format. Together with <see cref="IMetadataReader"/> and <see cref="IContentReader"/>
/// of any other module it yields a conversion route without a dedicated converter.
/// Implementations are stateless and thread-safe.
/// </summary>
/// <remarks>
/// A writer is found through the module that handles the target format, so every entry of <see cref="Targets"/>
/// must be a format that the same module registers. A module offers one writer that may serve several targets.
/// </remarks>
public interface IContentWriter {
    /// <summary>The formats this writer can produce.</summary>
    IReadOnlyList<FormatId> Targets { get; }

    /// <summary>
    /// Writes the book as <paramref name="target"/>. A failure throws and leaves the destination undefined,
    /// so the caller must discard it.
    /// </summary>
    /// <param name="target">One of <see cref="Targets"/>.</param>
    /// <param name="metadata">Bibliographic data and the cover of the source book.</param>
    /// <param name="content">The text of the source book; its resources are pulled by id on first use.</param>
    /// <param name="destination">A writable stream; the writer never closes it.</param>
    Task WriteAsync(
        FormatId target, FormatMetadata metadata, BookContent content, Stream destination, CancellationToken ct = default);
}
