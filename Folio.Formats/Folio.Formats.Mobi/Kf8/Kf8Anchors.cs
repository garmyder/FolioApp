// Folio.Formats.Mobi/Kf8/Kf8Anchors.cs

using System.Text;
using System.Text.RegularExpressions;
using Folio.Formats.Mobi.Text;

namespace Folio.Formats.Mobi.Kf8;

/// <summary>A place in a reassembled document: the document path and the id of the element (null = document start).</summary>
internal readonly record struct AnchorTarget(string Path, string? Id);

/// <summary>
/// Turns positions of the markup flow (as used by the NCX and by "kindle:pos" links) into "document + element id".
/// A position points at the start tag of the target element; when that tag has no id, one is injected into the document
/// bytes, so the shared markup builder can address the element like any other fragment.
/// </summary>
/// <remarks>Usage: call <see cref="Locate"/> for every position of interest, then <see cref="Apply"/> once.</remarks>
internal sealed partial class Kf8Anchors {
    private const string GeneratedIdPrefix = "kf8-";

    private readonly IReadOnlyList<ReadOnlyMemory<byte>> _parts;
    private readonly int _codepage;
    private readonly int[] _starts;
    private readonly int _total;

    // Resolved elements (document, tag offset) -> id, so that many positions inside one tag share a single anchor.
    private readonly Dictionary<(int Part, int Tag), string> _ids = [];
    private readonly Dictionary<int, List<(int Offset, string Id)>> _injections = [];

    /// <param name="parts">The documents in flow order: they are contiguous in the flow, so each one starts where the previous ended.</param>
    /// <param name="codepage">The codepage of the documents.</param>
    public Kf8Anchors(IReadOnlyList<ReadOnlyMemory<byte>> parts, int codepage) {
        _parts = parts;
        _codepage = codepage;
        _starts = new int[parts.Count];

        foreach (var (part, index) in parts.Select((part, index) => (part, index))) {
            _starts[index] = _total;
            _total += part.Length;
        }
    }

    /// <summary>Resolves a flow position, or returns null when it lies outside the book.</summary>
    public AnchorTarget? Locate(int position) {
        if (position < 0 || position >= _total) return null;

        var part = PartAt(position);
        var span = _parts[part].Span;
        var tag = FindTagStart(span, position - _starts[part]);
        var path = Kf8Source.PartPath(part);
        if (tag < 0) return new AnchorTarget(path, null);

        if (!_ids.TryGetValue((part, tag), out var id))
            _ids[(part, tag)] = id = ResolveId(part, span, tag);

        return new AnchorTarget(path, id.Length > 0 ? id : null);
    }

    /// <summary>Returns the documents with the requested ids injected; documents that needed none are returned as they are.</summary>
    public IReadOnlyList<ReadOnlyMemory<byte>> Apply() {
        if (_injections.Count == 0) return _parts;

        var result = new ReadOnlyMemory<byte>[_parts.Count];
        for (var i = 0; i < result.Length; i++)
            result[i] = _injections.TryGetValue(i, out var items) ? Inject(_parts[i].Span, items) : _parts[i];

        return result;
    }

    private int PartAt(int position) {
        var index = Array.BinarySearch(_starts, position);
        if (index < 0) return ~index - 1;

        // Empty documents share their start with the next one; the target belongs to the last of them.
        while (index + 1 < _starts.Length && _starts[index + 1] == position) index++;
        return index;
    }

    // Reads the id of the tag, or schedules a generated one. The id is derived from the flow position of the tag: unique and stable.
    private string ResolveId(int part, ReadOnlySpan<byte> span, int tagStart) {
        var tagText = MobiText.Decode(span[tagStart..(TagEnd(span, tagStart) + 1)], _codepage);
        if (IdAttribute().Match(tagText) is { Success: true } existing) return existing.Groups["value"].Value;

        var id = $"{GeneratedIdPrefix}{_starts[part] + tagStart}";
        if (!_injections.TryGetValue(part, out var items))
            _injections[part] = items = [];

        items.Add((tagStart + 1 + NameLength(span, tagStart + 1), id));
        return id;
    }

    private static byte[] Inject(ReadOnlySpan<byte> source, List<(int Offset, string Id)> items) {
        items.Sort((a, b) => a.Offset.CompareTo(b.Offset));

        var attributes = items.Select(item => Encoding.ASCII.GetBytes($" id=\"{item.Id}\"")).ToArray();
        var result = new byte[source.Length + attributes.Sum(attribute => attribute.Length)];

        int read = 0, write = 0;
        for (var i = 0; i < items.Count; i++) {
            var chunk = source[read..items[i].Offset];
            chunk.CopyTo(result.AsSpan(write));
            write += chunk.Length;
            read = items[i].Offset;

            attributes[i].CopyTo(result, write);
            write += attributes[i].Length;
        }

        source[read..].CopyTo(result.AsSpan(write));
        return result;
    }

    // The element a position refers to: the start tag at the position, or else the closest one before it.
    private static int FindTagStart(ReadOnlySpan<byte> span, int offset) {
        for (var i = Math.Min(offset, span.Length - 1); i >= 0; i--) {
            if (span[i] == (byte)'<' && i + 1 < span.Length && char.IsAsciiLetter((char)span[i + 1])) return i;
        }

        return -1;
    }

    // Quoted attribute values may legally contain '>'.
    private static int TagEnd(ReadOnlySpan<byte> span, int tagStart) {
        byte quote = 0;

        for (var i = tagStart + 1; i < span.Length; i++) {
            var b = span[i];
            if (quote != 0) {
                if (b == quote) quote = 0;
            } else if (b is (byte)'"' or (byte)'\'') {
                quote = b;
            } else if (b == (byte)'>') {
                return i;
            }
        }

        return span.Length - 1;
    }

    private static int NameLength(ReadOnlySpan<byte> span, int nameStart) {
        var length = 0;
        while (nameStart + length < span.Length && span[nameStart + length] is not ((byte)'/' or (byte)'>' or (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n'))
            length++;

        return length;
    }

    // Requires whitespace before "id", so "aid" and "data-id" do not match.
    [GeneratedRegex(@"\sid\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)')")]
    private static partial Regex IdAttribute();
}
