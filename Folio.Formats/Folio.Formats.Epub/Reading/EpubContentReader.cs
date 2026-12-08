// Folio.Formats.Epub/Reading/EpubContentReader.cs

using Folio.Formats.Abstractions;
using Folio.Formats.Abstractions.Content;
using Folio.Formats.Shared.Epub;
using Folio.Formats.Shared.Markup;

namespace Folio.Formats.Epub.Reading;

/// <summary>Reads EPUB 2 and EPUB 3 books: spine documents become chapters, the NCX/nav becomes the table of contents.</summary>
internal sealed class EpubContentReader : IContentReader {
    public Task<BookContent> ReadContentAsync(Stream content, string fileName, CancellationToken ct = default) =>
        // Unzipping and XML parsing are synchronous and CPU-bound; offload them so the caller's context is not blocked.
        Task.Run(() => Read(content, fileName, ct), ct);

    private static BookContent Read(Stream content, string fileName, CancellationToken ct) {
        var archive = EpubArchive.OpenCopy(content);
        var package = EpubPackage.Read(archive);

        var book = new MarkupBook(
            package.Title,
            package.Author,
            package.Language,
            package.Description,
            package.Spine,
            package.CoverImagePath,
            // The generated "Contents" pages are replaced by the reader's own chapter list.
            SkippedPaths: new[] { package.TocPagePath, package.NavigationPath }.OfType<string>().ToList(),
            Toc: EpubTocReader.Read(archive, package));

        return MarkupBookBuilder.Build(archive, book, fileName, ct);
    }
}
