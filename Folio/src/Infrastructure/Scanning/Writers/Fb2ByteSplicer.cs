// src/Infrastructure/Scanning/Writers/Fb2ByteSplicer.cs

using System.Text;

namespace Folio.Infrastructure.Scanning.Writers;

/// <summary>
/// Byte-level splice helper: replaces a text-coordinate slice [start, end) of a document
/// with new bytes, leaving every other byte of the original file untouched — including
/// bytes that aren't valid XML under the detected encoding (e.g. malformed &lt;body&gt;
/// markup), since only the replaced slice itself is ever re-encoded. Passing start == end
/// performs a pure insertion at that point.
/// </summary>
internal static class Fb2ByteSplicer {
    public static byte[] Splice(
        byte[] rawBytes, string fullText, Encoding encoding,
        int sliceStart, int sliceEnd, byte[] replacementBytes) {
        var prefixByteLength = encoding.GetByteCount(fullText.AsSpan(0, sliceStart));
        var suffixByteStart = encoding.GetByteCount(fullText.AsSpan(0, sliceEnd));

        var result = new byte[prefixByteLength + replacementBytes.Length + (rawBytes.Length - suffixByteStart)];
        Buffer.BlockCopy(rawBytes, 0, result, 0, prefixByteLength);
        Buffer.BlockCopy(replacementBytes, 0, result, prefixByteLength, replacementBytes.Length);
        Buffer.BlockCopy(rawBytes, suffixByteStart, result,
            prefixByteLength + replacementBytes.Length, rawBytes.Length - suffixByteStart);

        return result;
    }
}
