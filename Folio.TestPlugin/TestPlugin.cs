// Folio.TestPlugin/TestPlugin.cs

using Folio.PluginApi;

namespace Folio.TestPlugin;

public sealed class TestPlugin : IPlugin {
    private IPluginLogger? _logger;

    public string Id => "folio.test-plugin";
    public string Name => "Folio Test Plugin";
    public Version Version => new(1, 0, 0);

    public async Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _logger = host.Logger;
        _logger.Info($"{Name} initialized.");

        var authors = await host.Catalog.GetAuthorsAsync(ct);
        _logger.Info($"Catalog returned {authors.Count} authors.");

        if (authors.Count > 0) {
            var books = await host.Catalog.GetBooksByAuthorAsync(authors[0].AuthorId, ct);
            _logger.Info($"Author '{authors[0].FullName}' has {books.Count} books.");

            if (books.Count > 0) {
                var metadata = await host.Metadata.GetTitleMetadataAsync(books[0].BookId, ct);
                _logger.Info($"Title metadata for book {books[0].BookId}: '{metadata.Title}', " +
                             $"{metadata.Authors.Count} author(s), {metadata.Genres.Count} genre(s), " +
                             $"lang='{metadata.Language}', series='{metadata.SeriesName}' #{metadata.SeriesNumber}.");

                // var updateResult = await host.Metadata.UpdateTitleMetadataAsync(books[0].BookId, metadata, ct);
                // _logger.Info($"Round-trip update result: Success={updateResult.Success}, Error={updateResult.Error}");

                var reread = await host.Metadata.GetTitleMetadataAsync(books[0].BookId, ct);
                _logger.Info($"Re-read after update: '{reread.Title}', {reread.Genres.Count} genre(s), " +
                             $"lang='{reread.Language}', series='{reread.SeriesName}' #{reread.SeriesNumber}.");
            }
        }
    }

    public Task EnableAsync(CancellationToken ct = default) {
        _logger?.Info($"{Name} enabled.");
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken ct = default) {
        _logger?.Info($"{Name} disabled.");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() {
        _logger?.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }
}