// src/Application/Organizing/NamingPlaceholders.cs

using Folio.Naming;

namespace Folio.Application.Organizing;

/// <summary>The placeholder tokens available to rule templates, and their values for a book.</summary>
internal sealed class NamingPlaceholders {
    private readonly Dictionary<string, Func<NamingBook, string>> _providers = new() {
        ["{AuthorName}"] = book => book.AuthorName,
        ["{AuthorFirstName}"] = book => FirstAuthor(book).FirstName ?? string.Empty,
        ["{AuthorLastName}"] = book => FirstAuthor(book).LastName,
        ["{Title}"] = book => book.Title,
        ["{SeriesName}"] = book => book.SeriesName ?? string.Empty,
        ["{SeriesNumber}"] = book => book.SeriesNumber ?? string.Empty
    };

    /// <summary>Tokens in registration order, e.g. for the rule editor.</summary>
    public IReadOnlyList<string> Tokens => [.. _providers.Keys];

    /// <summary>Substitutes every token found in <paramref name="template"/>.</summary>
    /// <exception cref="PlaceholderResolutionException">A used token cannot be resolved for this book.</exception>
    public string Resolve(string template, NamingBook book) {
        var result = template;

        foreach (var (token, provider) in _providers) {
            // A provider runs only when its token is used: a template without the
            // first-author tokens must work for a book that has no authors.
            if (result.Contains(token, StringComparison.Ordinal))
                result = result.Replace(token, provider(book), StringComparison.Ordinal);
        }

        return result;
    }

    /// <summary>The first author decides {AuthorFirstName}/{AuthorLastName}; {AuthorName} still lists everyone.</summary>
    private static NamingAuthor FirstAuthor(NamingBook book) =>
        book.Authors is [var first, ..]
            ? first
            : throw new PlaceholderResolutionException(
                $"{{AuthorFirstName}}/{{AuthorLastName}} need an author — \"{book.Title}\" has none.");
}
