// src/Application/Books/Queries/FindExistingBooks/BookMatcher.cs

using System.Text.RegularExpressions;
using Folio.Core.Interfaces.Repositories;

namespace Folio.Application.Books.Queries.FindExistingBooks;

/// <summary>
/// Decides whether a book named by an outside source is already in the library. Names and titles come from
/// different sources and are spelled a little differently, so they are compared in a normalized form: case,
/// "ё" and punctuation do not matter, and service tags in square brackets such as "[litres]" are ignored in titles.
/// The result is a hint, not proof: a different edition or another transliteration is not recognized.
/// </summary>
internal static partial class BookMatcher {
    /// <summary>A library author with the words of the name, ready for comparing.</summary>
    internal sealed record IndexedAuthor(long AuthorId, HashSet<string> Words);

    public static IReadOnlyList<IndexedAuthor> IndexAuthors(IEnumerable<AuthorNameRow> rows) =>
        [.. rows.Select(r => new IndexedAuthor(r.AuthorId, NameWords($"{r.LastName} {r.FirstName} {r.MiddleName}")))];

    /// <summary>Ids of the library authors that are the same person as any of the given names.</summary>
    public static HashSet<long> FindAuthorIds(IReadOnlyList<IndexedAuthor> authors, IEnumerable<string> names) {
        var wanted = names.Select(NameWords).Where(words => words.Count > 0).ToList();
        if (wanted.Count == 0)
            return [];

        return [.. authors.Where(a => wanted.Any(words => SameName(words, a.Words))).Select(a => a.AuthorId)];
    }

    /// <summary>For each author id: the normalized titles of the author's books.</summary>
    public static Dictionary<long, HashSet<string>> IndexTitles(IEnumerable<BookTitleRow> rows) {
        var titlesByAuthor = new Dictionary<long, HashSet<string>>();

        foreach (var row in rows) {
            var key = TitleKey(row.Title);
            if (key.Length == 0)
                continue;

            foreach (var authorId in row.AuthorIds) {
                if (!titlesByAuthor.TryGetValue(authorId, out var titles))
                    titlesByAuthor[authorId] = titles = [];

                titles.Add(key);
            }
        }

        return titlesByAuthor;
    }

    /// <summary>True when one of the authors has a book with this title.</summary>
    public static bool HasBook(
        IReadOnlyDictionary<long, HashSet<string>> titlesByAuthor, IEnumerable<long> authorIds, string title) {
        var key = TitleKey(title);

        return key.Length > 0
               && authorIds.Any(id => titlesByAuthor.TryGetValue(id, out var titles) && titles.Contains(key));
    }

    /// <summary>The words of a name: lower case, "ё" as "е", letters and digits only.</summary>
    public static HashSet<string> NameWords(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. NonWord().Split(Fold(text)).Where(word => word.Length > 0)];

    /// <summary>A title reduced to its letters and digits: no case, no punctuation or spaces, no [bracketed tags].</summary>
    public static string TitleKey(string? title) =>
        string.IsNullOrWhiteSpace(title)
            ? string.Empty
            : NonWord().Replace(Fold(BracketedPart().Replace(title, " ")), string.Empty);

    /// <summary>
    /// The same person: identical words, or one name (of at least two words) contained in the other, as
    /// "Громыко Ольга" in "Громыко Ольга Николаевна". A lone word never matches a longer name: a surname alone is ambiguous.
    /// </summary>
    public static bool SameName(HashSet<string> a, HashSet<string> b) {
        if (a.Count == 0 || b.Count == 0)
            return false;

        if (a.SetEquals(b))
            return true;

        var (small, large) = a.Count <= b.Count ? (a, b) : (b, a);
        return small.Count >= 2 && small.IsSubsetOf(large);
    }

    private static string Fold(string text) => text.ToLowerInvariant().Replace('ё', 'е');

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWord();

    [GeneratedRegex(@"\[[^\]]*\]")]
    private static partial Regex BracketedPart();
}
