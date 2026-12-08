// Folio.Formats.Mobi/Container/StreamBytes.cs

namespace Folio.Formats.Mobi.Container;

/// <summary>Gets the bytes of the stream that the host hands to a reader.</summary>
internal static class StreamBytes {
    // The scanner passes a stream that is already loaded, so its buffer is reused when possible.
    public static ReadOnlyMemory<byte> ReadAll(Stream content) {
        if (content is MemoryStream memory && memory.TryGetBuffer(out var buffer))
            return buffer.AsMemory();

        using var copy = new MemoryStream();
        content.CopyTo(copy);
        return copy.ToArray();
    }
}
