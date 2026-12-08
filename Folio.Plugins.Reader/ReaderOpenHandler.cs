// Folio.Plugins.Reader/ReaderOpenHandler.cs

using Folio.Contracts;
using Folio.PluginApi;

namespace Folio.Plugins.Reader;

/// <summary>Lets the host open books in the reader (double-click in the books grid).</summary>
internal sealed class ReaderOpenHandler(IFormatApi formats, Func<long, Task> openAsync) : IBookOpenHandler {
    public bool CanOpen(BookFormat format) => formats.CanReadContent(format);

    public Task OpenAsync(long bookId, CancellationToken ct = default) => openAsync(bookId);
}
