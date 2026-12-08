// Folio.Formats/Shared/ChapterSlicer.cs

using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Shared;

/// <summary>Turns a list of blocks into chapters, splitting only huge ones so a FlowDocument stays fast to paginate.</summary>
internal static class ChapterSlicer {
    // Every split shows up as a partially filled page, so only really huge sections are split.
    internal const int MaxCharsPerChapter = 120_000;

    /// <summary>Adds the blocks as one or more chapters and returns the index of the first added chapter.</summary>
    public static int AddChapters(List<Chapter> chapters, string title, IReadOnlyList<ContentBlock> blocks) {
        var first = chapters.Count;
        chapters.AddRange(SliceByLength(blocks).Select(slice => new Chapter(title, slice)));

        return first;
    }

    // Splits at block boundaries so that each slice stays under the character budget.
    private static IEnumerable<List<ContentBlock>> SliceByLength(IReadOnlyList<ContentBlock> blocks) {
        var slice = new List<ContentBlock>();
        var length = 0;

        foreach (var block in blocks) {
            var blockLength = ContentMetrics.CountBlocks([block]);
            if (slice.Count > 0 && length + blockLength > MaxCharsPerChapter) {
                yield return slice;
                slice = [];
                length = 0;
            }

            slice.Add(block);
            length += blockLength;
        }

        if (slice.Count > 0) yield return slice;
    }
}
