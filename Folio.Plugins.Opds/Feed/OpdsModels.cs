// Folio.Plugins.Opds/Feed/OpdsModels.cs

namespace Folio.Plugins.Opds.Feed;

/// <summary>A link of a feed or an entry; Href is already resolved to an absolute address.</summary>
public sealed record OpdsLink(Uri Href, string? Rel, string? Type, string? Title);

/// <summary>A download link of a book, in a format Folio can import.</summary>
public sealed record OpdsDownload(Uri Href, OpdsFormat Format);

/// <summary>What an entry is: a folder to open, a book to download, or plain information.</summary>
public enum OpdsEntryKind {
    Navigation,
    Book,
    Info
}

/// <summary>One entry of a catalog feed.</summary>
public sealed record OpdsEntry {
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required OpdsEntryKind Kind { get; init; }
    public IReadOnlyList<string> Authors { get; init; } = [];

    /// <summary>Plain-text description (the HTML of the source is converted).</summary>
    public string Summary { get; init; } = string.Empty;

    public string? Language { get; init; }

    /// <summary>Publication date or year exactly as the catalog gives it.</summary>
    public string? Issued { get; init; }

    public IReadOnlyList<string> Categories { get; init; } = [];

    /// <summary>The feed to open for a Navigation entry.</summary>
    public Uri? NavigationUrl { get; init; }

    /// <summary>Full-size cover; falls back to the thumbnail when the catalog offers only one image.</summary>
    public Uri? CoverUrl { get; init; }

    /// <summary>Small cover for lists; falls back to the full-size cover.</summary>
    public Uri? ThumbnailUrl { get; init; }

    /// <summary>Importable formats in the catalog's own order; empty unless Kind is Book.</summary>
    public IReadOnlyList<OpdsDownload> Downloads { get; init; } = [];

    /// <summary>Other feeds the entry points to ("all books of this author", "this series", ...).</summary>
    public IReadOnlyList<OpdsLink> RelatedLinks { get; init; } = [];
}

/// <summary>A parsed catalog page.</summary>
/// <param name="SearchTemplate">Absolute search address containing {searchTerms}, or null when the catalog offers no search.</param>
public sealed record OpdsFeed(
    string Title,
    IReadOnlyList<OpdsEntry> Entries,
    Uri? NextUrl,
    string? SearchTemplate) {
    private const string Placeholder = "{searchTerms}";

    /// <summary>Builds the search address for the given text, or null when the catalog offers no search.</summary>
    public Uri? BuildSearchUri(string searchTerms) =>
        SearchTemplate is null
            ? null
            : new Uri(SearchTemplate.Replace(Placeholder, Uri.EscapeDataString(searchTerms.Trim())));
}
