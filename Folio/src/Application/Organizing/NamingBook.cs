// src/Application/Organizing/NamingBook.cs

using Folio.Core.Domain;

namespace Folio.Application.Organizing;

/// <summary>An author as seen by the naming rules.</summary>
internal sealed record NamingAuthor(string? FirstName, string LastName, string? MiddleName);

/// <summary>
/// Everything the naming rules know about a book. Independent of the database entity and of
/// BookDto, so the same rules run for books already in the library and for files being imported.
/// </summary>
internal sealed record NamingBook(
    string Title,
    IReadOnlyList<NamingAuthor> Authors,
    string? SeriesName,
    string? SeriesNumber,
    string? Language) {
    /// <summary>All authors, formatted exactly like <see cref="Author.Name"/> and joined by commas.</summary>
    public string AuthorName =>
        string.Join(", ", Authors.Select(a => Author.FormatName(a.FirstName, a.LastName, a.MiddleName)));
}
