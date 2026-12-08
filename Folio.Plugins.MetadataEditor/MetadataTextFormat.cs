// Folio.Plugins.MetadataEditor/MetadataTextFormat.cs

using System;
using System.Collections.Generic;
using System.Linq;
using Folio.Contracts.DTOs;

namespace Folio.Plugins.MetadataEditor;

/// <summary>
/// Shared text <-> DTO conversion helpers used by the metadata editor.
/// Authors are formatted for read-only display only — never parsed back from text,
/// since author identity is managed exclusively from the Authors tab.
/// </summary>
internal static class MetadataTextFormat {
    private static string FormatAuthor(AuthorNameDto a) =>
        string.Join(' ', new[] { a.LastName, a.FirstName, a.MiddleName }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public static string FormatAuthors(IReadOnlyList<AuthorNameDto> authors) =>
        string.Join(Environment.NewLine, authors.Select(FormatAuthor));

    public static bool AuthorsEqual(IReadOnlyList<AuthorNameDto> a, IReadOnlyList<AuthorNameDto> b) =>
        a.SequenceEqual(b);

    public static string FormatGenres(IReadOnlyList<string> genres) => string.Join(", ", genres);

    public static IReadOnlyList<string> ParseGenres(string text) =>
        text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    public static bool GenresEqual(IReadOnlyList<string> a, IReadOnlyList<string> b) =>
        a.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(b);
}
