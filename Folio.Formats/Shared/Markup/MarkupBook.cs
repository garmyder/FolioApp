// Folio.Formats/Shared/Markup/MarkupBook.cs

namespace Folio.Formats.Shared.Markup;

/// <summary>A document of the book's reading order; a non-linear item is skipped by readers.</summary>
internal sealed record SpineItem(string Path, bool Linear);

/// <summary>A table-of-contents entry as declared in the book, pointing at a document path and an optional anchor.</summary>
internal sealed record RawTocEntry(string Title, string Path, string? Fragment, IReadOnlyList<RawTocEntry> Children);

/// <summary>
/// A book as a set of XHTML documents plus the descriptive data the builder needs, independent of the container
/// it came from (an EPUB archive, or documents reassembled from another format).
/// </summary>
/// <param name="SkippedPaths">Generated pages (e.g. "Contents") that the reader's own chapter list replaces.</param>
internal sealed record MarkupBook(
    string? Title,
    string? Author,
    string? Language,
    string? Description,
    IReadOnlyList<SpineItem> Spine,
    string? CoverImagePath,
    IReadOnlyCollection<string> SkippedPaths,
    IReadOnlyList<RawTocEntry> Toc);
