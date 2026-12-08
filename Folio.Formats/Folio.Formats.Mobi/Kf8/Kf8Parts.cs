// Folio.Formats.Mobi/Kf8/Kf8Parts.cs

using Folio.Formats.Mobi.Index;

namespace Folio.Formats.Mobi.Kf8;

/// <summary>
/// Reassembles the XHTML documents of a KF8 book. The markup flow stores each document as a skeleton
/// (the document without its body content) immediately followed by its fragments; the skeleton and fragment
/// tables say where every fragment belongs.
/// </summary>
internal static class Kf8Parts {
    // Skeleton rows: tag 1 = number of fragments, tag 6 = (start, length) of the skeleton in the flow.
    private const int FragmentCountTag = 1;
    private const int GeometryTag = 6;

    /// <summary>Returns the raw bytes of every document, in reading order.</summary>
    /// <exception cref="MobiFormatException">The tables do not describe the flow consistently.</exception>
    public static IReadOnlyList<ReadOnlyMemory<byte>> Assemble(
        ReadOnlyMemory<byte> flow, IndexTable skeletons, IndexTable fragments) {
        if (skeletons.Entries.Count == 0)
            throw new MobiFormatException("The book has no skeleton table.");

        var parts = new List<ReadOnlyMemory<byte>>(skeletons.Entries.Count);
        var nextFragment = 0;

        foreach (var skeleton in skeletons.Entries) {
            var count = skeleton.First(FragmentCountTag) ?? 0;
            var geometry = skeleton.Values(GeometryTag);
            if (geometry.Count < 2)
                throw new MobiFormatException($"Skeleton {skeleton.Name} has no position.");

            var start = geometry[0];
            var inserts = new List<(int Position, int Length)>(count);

            for (var i = 0; i < count; i++) {
                if (nextFragment >= fragments.Entries.Count)
                    throw new MobiFormatException("The fragment table ends before the skeleton table does.");

                var fragment = fragments.Entries[nextFragment++];
                var fragmentGeometry = fragment.Values(GeometryTag);

                // A fragment's name is the position at which it is inserted, counted from the start of the flow.
                if (InsertPosition(fragment) is not { } insertAt || fragmentGeometry.Count < 2)
                    throw new MobiFormatException($"Fragment {fragment.Name} is malformed.");

                inserts.Add((insertAt - start, fragmentGeometry[1]));
            }

            parts.Add(Combine(flow.Span, start, geometry[1], inserts));
        }

        return parts;
    }

    /// <summary>The flow position at which a fragment is inserted: its name holds that position as a decimal number.</summary>
    public static int? InsertPosition(IndexEntry fragment) =>
        int.TryParse(fragment.Name, out var position) ? position : null;

    private static byte[] Combine(ReadOnlySpan<byte> flow, int start, int skeletonLength, List<(int Position, int Length)> inserts) {
        var total = skeletonLength + inserts.Sum(insert => insert.Length);
        if (start < 0 || skeletonLength < 0 || (long)start + total > flow.Length)
            throw new MobiFormatException("A document lies outside the markup flow.");

        var part = new byte[total];
        flow.Slice(start, skeletonLength).CopyTo(part);

        // Fragments are stored right after their skeleton, in the order of insertion; positions refer to the growing document.
        var length = skeletonLength;
        var source = start + skeletonLength;
        foreach (var (position, fragmentLength) in inserts) {
            if (position < 0 || position > length)
                throw new MobiFormatException("A fragment is inserted outside its document.");

            Array.Copy(part, position, part, position + fragmentLength, length - position);
            flow.Slice(source, fragmentLength).CopyTo(part.AsSpan(position));

            length += fragmentLength;
            source += fragmentLength;
        }

        return part;
    }
}
