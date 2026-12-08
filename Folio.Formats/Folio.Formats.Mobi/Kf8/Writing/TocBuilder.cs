// Folio.Formats.Mobi/Kf8/Writing/TocBuilder.cs

using Folio.Formats.Mobi.Kf8.Writing.Markup;
using Folio.Formats.Shared.Markup;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Places the table of contents in the markup flow. The KF8 table is flat and its entries tile the text: every entry runs up to
/// the next one, so the first entry of each document starts at the start of the document, however far into it its anchor is.
/// </summary>
internal static class TocBuilder {
    /// <summary>The entries of a (possibly nested) table of contents in reading order; entries without a target are dropped.</summary>
    public static IReadOnlyList<TocItem> Flatten(IReadOnlyList<RawTocEntry> entries) {
        var items = new List<TocItem>();
        Add(entries);
        return items;

        void Add(IReadOnlyList<RawTocEntry> level) {
            foreach (var entry in level) {
                if (entry.Path.Length > 0) items.Add(new TocItem(entry.Title, entry.Path, entry.Fragment));
                Add(entry.Children);
            }
        }
    }

    /// <param name="packageDirectory">The folder of the package document; documents that the table does not mention are labelled with their path relative to it.</param>
    public static IReadOnlyList<TocPoint> Build(IReadOnlyList<MarkupDocument> documents, IEnumerable<TocItem> items, string packageDirectory) {
        var numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < documents.Count; i++) numbers.TryAdd(documents[i].Path, i);

        // Entries of one document keep their order. An anchor that does not exist is replaced by the start of the document.
        var perDocument = new SortedDictionary<int, List<(string Label, string? Anchor)>>();
        foreach (var item in items) {
            if (!numbers.TryGetValue(item.Path, out var number)) continue;

            var anchor = string.IsNullOrEmpty(item.Anchor) || !documents[number].Anchors.ContainsKey(item.Anchor) ? null : item.Anchor;
            if (!perDocument.TryGetValue(number, out var rows)) perDocument[number] = rows = [];
            rows.Add((item.Label, anchor));
        }

        // A document that no entry points to still gets one, labelled with its file name.
        for (var i = 0; i < documents.Count; i++)
            if (!perDocument.ContainsKey(i)) perDocument[i] = [(RelativePath(packageDirectory, documents[i].Path), null)];

        var points = new List<TocPoint>();
        foreach (var (number, rows) in perDocument) {
            var document = documents[number];
            var placed = rows
                .Select((row, index) => {
                    var offset = row.Anchor is null ? 0 : document.Anchors[row.Anchor];
                    var start = index == 0 || row.Anchor is null ? document.Start : document.Start + document.InsertOffset + offset;
                    return new TocPoint(start, number, offset, row.Label);
                })
                .OrderBy(point => point.Start);             // a stable sort: equal starts keep the order of the table

            // Entries that begin at the same place are one entry: the first of them stays.
            int? previous = null;
            foreach (var point in placed) {
                if (point.Start != previous) points.Add(point);
                previous = point.Start;
            }
        }

        return points;
    }

    /// <summary>The path of a document relative to the folder of the package document, with '/' separators.</summary>
    internal static string RelativePath(string directory, string path) {
        if (directory.Length == 0) return path;

        var from = directory.Trim('/').Split('/');
        var to = path.Split('/');

        var common = 0;
        while (common < from.Length && common < to.Length - 1 && from[common] == to[common]) common++;

        return string.Join('/', Enumerable.Repeat("..", from.Length - common).Concat(to[common..]));
    }
}
