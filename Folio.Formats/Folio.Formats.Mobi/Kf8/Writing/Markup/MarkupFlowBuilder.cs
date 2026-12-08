// Folio.Formats.Mobi/Kf8/Writing/Markup/MarkupFlowBuilder.cs

using System.Buffers;
using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>
/// Builds the markup flow: transforms the documents in reading order, places them one after another (skeleton, then fragment)
/// and resolves the links between them once every target position is known.
/// </summary>
internal static class MarkupFlowBuilder {
    public static MarkupFlow Build(IReadOnlyList<(string Path, string Text)> documents, MarkupResources resources) {
        var transformer = new MarkupTransformer(resources, documents.Select(d => d.Path).ToHashSet(StringComparer.Ordinal));
        var transformed = documents.Select(d => transformer.Transform(d.Path, d.Text)).ToList();

        var numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < transformed.Count; i++) numbers.TryAdd(transformed[i].Path, i);

        var flow = new ArrayBufferWriter<byte>();
        var placed = new List<MarkupDocument>(transformed.Count);

        foreach (var document in transformed) {
            var fragment = ResolveLinks(document, transformed, numbers);
            var skeletonBytes = Encoding.UTF8.GetBytes(document.Skeleton);
            var fragmentBytes = Encoding.UTF8.GetBytes(fragment);

            placed.Add(new MarkupDocument(document.Path, flow.WrittenCount, document.Skeleton, skeletonBytes.Length, fragment,
                fragmentBytes.Length, document.InsertOffset, document.BodyAid, document.Anchors));

            flow.Write(skeletonBytes);
            flow.Write(fragmentBytes);
        }

        return new MarkupFlow(placed, flow.WrittenSpan.ToArray());
    }

    /// <summary>
    /// Replaces the placeholders of a fragment with <c>kindle:pos:fid:NNNN:off:NNNNNNNNNN</c>: the number of the target document
    /// and the offset of the target element inside its fragment (0, the start of the document, when the anchor is unknown).
    /// </summary>
    private static string ResolveLinks(TransformedDocument document, List<TransformedDocument> all, Dictionary<string, int> numbers) {
        if (document.Links.Count == 0) return document.Fragment;

        var fragment = new StringBuilder(document.Fragment);
        foreach (var link in document.Links) {
            var number = numbers[link.TargetPath];
            var offset = link.TargetAnchor is { } anchor && all[number].Anchors.TryGetValue(anchor, out var known) ? known : 0;
            var reference = $"kindle:pos:fid:{Base32.Encode(number, 4)}:off:{Base32.Encode(offset, 10)}";

            for (var k = 0; k < reference.Length; k++) fragment[link.Position + k] = reference[k];
        }

        return fragment.ToString();
    }
}
