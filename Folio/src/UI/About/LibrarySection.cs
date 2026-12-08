// src/UI/About/LibrarySection.cs

using System.IO;
using Folio.Application.Authors.Queries.GetAllAuthors;
using Folio.Application.Books.Queries.GetBookCount;
using Folio.Core.Interfaces;
using MediatR;

namespace Folio.UI.About;

/// <summary>Active library details: file path, database size and book/author counts.</summary>
public sealed class LibrarySection(ILibraryRegistryService registry, IMediator mediator) : IAboutSection {
    public string Title => "Library";

    public async ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default) {
        if (registry.CurrentLibraryPath is not { } path || !File.Exists(path))
            return [new("Library", "No active library")];

        var bookCount = await mediator.Send(new GetBookCountQuery(), ct);
        var authorCount = (await mediator.Send(new GetAllAuthorsQuery(), ct)).Count;

        return [
            new("File", path),
            new("Database size", FormatSize(new FileInfo(path).Length)),
            new("Books", bookCount.ToString("N0")),
            new("Authors", authorCount.ToString("N0"))
        ];
    }

    private static string FormatSize(long bytes) => bytes switch {
        >= 1L << 20 => $"{bytes / (1024.0 * 1024):F1} MB",
        >= 1L << 10 => $"{bytes / 1024.0:F0} KB",
        _ => $"{bytes} B"
    };
}
