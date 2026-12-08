// Folio.Formats.Mobi/Kf8/Kf8LinkMap.cs

using System.Text;
using Folio.Formats.Mobi.Index;

namespace Folio.Formats.Mobi.Kf8;

/// <summary>
/// Maps every "kindle:pos" reference of a book to an ordinary "document#id" reference. Positions are located through
/// <see cref="Kf8Anchors"/>, so the map must be built before <see cref="Kf8Anchors.Apply"/>.
/// </summary>
internal static class Kf8LinkMap {
    private static readonly byte[] Prefix = Encoding.ASCII.GetBytes(Kf8Links.PositionPrefix);

    /// <summary>Returns the new reference of every distinct "kindle:pos" reference found; references that cannot be resolved are left out.</summary>
    public static IReadOnlyDictionary<string, string> Build(
        IReadOnlyList<ReadOnlyMemory<byte>> parts, IndexTable fragments, Kf8Anchors anchors) {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var part in parts) {
            foreach (var reference in FindReferences(part.Span)) {
                if (!map.ContainsKey(reference) && Resolve(reference, fragments, anchors) is { } target)
                    map[reference] = target;
            }
        }

        return map;
    }

    // A reference is a fragment (its name is the position where the fragment starts) plus an offset inside it.
    private static string? Resolve(string reference, IndexTable fragments, Kf8Anchors anchors) {
        if (!Kf8Links.TryParsePosition(reference, out var fragment, out var offset)
            || fragment >= fragments.Entries.Count
            || Kf8Parts.InsertPosition(fragments.Entries[fragment]) is not { } start
            || anchors.Locate(start + offset) is not { } target)
            return null;

        return target.Id is null ? target.Path : $"{target.Path}#{target.Id}";
    }

    // References are plain ASCII inside quoted attribute values, so the raw bytes can be scanned without decoding the document.
    private static List<string> FindReferences(ReadOnlySpan<byte> markup) {
        var references = new List<string>();

        for (var from = 0; from < markup.Length;) {
            var found = markup[from..].IndexOf(Prefix);
            if (found < 0) break;

            var start = from + found;
            var length = markup[start..].IndexOfAny((byte)'"', (byte)'\'');
            if (length < 0) break;

            references.Add(Encoding.ASCII.GetString(markup.Slice(start, length)));
            from = start + length;
        }

        return references;
    }
}
