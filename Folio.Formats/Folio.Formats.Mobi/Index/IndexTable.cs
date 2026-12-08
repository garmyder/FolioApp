// Folio.Formats.Mobi/Index/IndexTable.cs

namespace Folio.Formats.Mobi.Index;

/// <summary>One row of an index: its name and the numeric values of the tags it carries.</summary>
internal sealed record IndexEntry(string Name, IReadOnlyDictionary<int, IReadOnlyList<int>> Tags) {
    /// <summary>The values of a tag, or an empty list when the row does not carry it.</summary>
    public IReadOnlyList<int> Values(int tag) => Tags.TryGetValue(tag, out var values) ? values : [];

    public int? First(int tag) => Values(tag) is [var first, ..] ? first : null;
}

/// <summary>An index (skeleton, fragment, NCX, ...): its rows plus the compiled string table (CNCX) they point into.</summary>
internal sealed record IndexTable(IReadOnlyList<IndexEntry> Entries, IReadOnlyDictionary<int, string> Strings) {
    public static IndexTable Empty { get; } = new([], new Dictionary<int, string>());

    /// <summary>Resolves an offset into the string table, or null when it points nowhere.</summary>
    public string? String(int offset) => Strings.GetValueOrDefault(offset);
}
