// Folio.Formats.Mobi/Kf8/Kf8Toc.cs

using System.Text.RegularExpressions;
using Folio.Formats.Mobi.Index;
using Folio.Formats.Shared.Markup;

namespace Folio.Formats.Mobi.Kf8;

/// <summary>Builds the table of contents of a KF8 book from its NCX index.</summary>
internal static partial class Kf8Toc {
    // NCX rows: tag 1 = position of the target in the markup flow, tag 3 = offset of the label in the CNCX, tag 21 = parent row.
    private const int PositionTag = 1;
    private const int LabelTag = 3;
    private const int ParentTag = 21;

    private sealed record Row(string Title, AnchorTarget? Target, int? Parent);

    /// <summary>
    /// Returns the entries as a tree. Rows are not necessarily stored depth first (a book can list its
    /// parts first and their chapters after them), so the tree follows the parent links.
    /// </summary>
    public static IReadOnlyList<RawTocEntry> Build(IndexTable ncx, Kf8Anchors anchors) {
        var rows = ncx.Entries.Select((entry, index) => ReadRow(ncx, entry, index, anchors)).ToList();
        var children = Enumerable.Range(0, rows.Count)
            .Where(i => rows[i].Parent is not null)
            .ToLookup(i => rows[i].Parent!.Value);

        return [.. Enumerable.Range(0, rows.Count).Where(i => rows[i].Parent is null).Select(Make)];

        // A target that cannot be located gets an empty path: the shared builder drops such an entry and promotes its children.
        RawTocEntry Make(int index) =>
            new(rows[index].Title, rows[index].Target?.Path ?? string.Empty, rows[index].Target?.Id, [.. children[index].Select(Make)]);
    }

    private static Row ReadRow(IndexTable ncx, IndexEntry entry, int index, Kf8Anchors anchors) {
        var label = entry.First(LabelTag) is { } offset ? ncx.String(offset) : null;
        var target = entry.First(PositionTag) is { } position ? anchors.Locate(position) : null;

        // A parent that is missing or out of range makes the row a root instead of losing it.
        var parent = entry.First(ParentTag) is { } p && p >= 0 && p < ncx.Entries.Count && p != index ? p : (int?)null;

        return new Row(Whitespace().Replace(label ?? string.Empty, " ").Trim(), target, parent);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
