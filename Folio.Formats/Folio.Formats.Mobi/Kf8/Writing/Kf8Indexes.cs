// Folio.Formats.Mobi/Kf8/Writing/Kf8Indexes.cs

using Folio.Formats.Mobi.Kf8.Writing.Markup;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The three indexes of a KF8 book and the CNCX records their entries refer to.</summary>
internal sealed record Kf8Indexes(
    IReadOnlyList<IndexRow> Skeleton,
    IReadOnlyList<IndexRow> Fragments,
    IReadOnlyList<IndexRow> Ncx,
    IReadOnlyList<byte[]> FragmentCncx,
    IReadOnlyList<byte[]> NcxCncx);

/// <summary>Describes the markup flow and the table of contents with index entries.</summary>
internal static class Kf8IndexBuilder {
    public static Kf8Indexes Build(MarkupFlow flow, IReadOnlyList<TocPoint> toc) {
        var selectors = new CncxBuilder();
        var skeleton = new List<IndexRow>(flow.Documents.Count);
        var fragments = new List<IndexRow>(flow.Documents.Count);

        for (var i = 0; i < flow.Documents.Count; i++) {
            var document = flow.Documents[i];

            // The skeleton: its place in the flow (given twice, as the format wants) and one fragment.
            skeleton.Add(Entry($"SKEL{i:D10}", (1, [1, 1]), (6, [document.Start, document.SkeletonLength, document.Start, document.SkeletonLength])));

            // The fragment: named after the position where it is inserted, selected by the aid of the body element of its skeleton.
            var selector = selectors.Add($"P-//*[@aid='{document.BodyAid}']");
            fragments.Add(Entry($"{document.Start + document.InsertOffset:D10}", (2, [selector]), (3, [i]), (4, [i]), (6, [0, document.FragmentLength])));
        }

        var labels = new CncxBuilder();
        var width = (toc.Count - 1).ToString().Length;             // names are zero-padded to the width of the last index
        var ncx = new List<IndexRow>(toc.Count);

        for (var i = 0; i < toc.Count; i++) {
            var end = i + 1 < toc.Count ? toc[i + 1].Start : flow.Bytes.Length;
            ncx.Add(Entry(i.ToString().PadLeft(width, '0'),
                (1, [toc[i].Start]), (2, [end - toc[i].Start]), (3, [labels.Add(toc[i].Label)]), (4, [0]), (6, [toc[i].Document, toc[i].Offset])));
        }

        return new Kf8Indexes(skeleton, fragments, ncx, selectors.Records, labels.Records);
    }

    private static IndexRow Entry(string name, params (int Tag, int[] Values)[] tags) =>
        new(name, tags.ToDictionary(tag => tag.Tag, tag => tag.Values));
}
