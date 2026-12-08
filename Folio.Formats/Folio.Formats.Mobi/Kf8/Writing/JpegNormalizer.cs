// Folio.Formats.Mobi/Kf8/Writing/JpegNormalizer.cs

using System.Buffers.Binary;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>
/// Prepares a JPEG the way kindling does: EXIF and XMP data (APP1) and extended JFIF segments are dropped, a JFIF header comes first
/// (a standard one when the file has none) and its density unit is set to dots per inch. Version and density values are kept;
/// the image data is not touched.
/// </summary>
internal static class JpegNormalizer {
    private const byte Marker = 0xFF;
    private const byte StartOfScan = 0xDA;
    private const byte Application0 = 0xE0;
    private const byte Application1 = 0xE1;
    private const int DensityUnitOffset = 11;               // inside the JFIF segment, counted from its marker
    private const int MinJfifLength = 16;

    private static readonly byte[] DefaultJfif = Convert.FromHexString("FFE000104A46494600010101000100010000");

    public static byte[] Normalize(byte[] data) {
        if (data.Length < 4 || data[0] != Marker || data[1] != 0xD8) return data;      // not a JPEG

        var segments = new List<(byte Marker, int Start, int Length)>();
        var position = 2;
        while (position + 4 <= data.Length && data[position] == Marker && data[position + 1] != StartOfScan) {
            var length = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(position + 2));
            if (length < 2 || position + 2 + length > data.Length) break;               // damaged: keep the rest as it is

            segments.Add((data[position + 1], position, 2 + length));
            position += 2 + length;
        }

        byte[]? jfif = null;
        var kept = new List<(int Start, int Length)>();
        foreach (var (marker, start, length) in segments) {
            var segment = data.AsSpan(start, length);

            if (marker == Application1) continue;                                       // EXIF, XMP
            if (marker == Application0 && segment[4..9].SequenceEqual("JFIF\0"u8) && jfif is null && length >= MinJfifLength) {
                jfif = segment.ToArray();
                continue;
            }

            if (marker == Application0 && segment[4..9].SequenceEqual("JFXX\0"u8)) continue;

            kept.Add((start, length));
        }

        jfif ??= DefaultJfif.ToArray();
        jfif[DensityUnitOffset] = 1;

        var result = new List<byte>(data.Length + DefaultJfif.Length) { data[0], data[1] };
        result.AddRange(jfif);
        foreach (var (start, length) in kept) result.AddRange(data.AsSpan(start, length));
        result.AddRange(data.AsSpan(position));
        return [.. result];
    }
}
