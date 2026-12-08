// Folio.Formats.Mobi/Kf8/Writing/ExthBuilder.cs

using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>Builds the EXTH block of record 0: a list of typed records (a type may repeat, e.g. several authors).</summary>
internal static class ExthBuilder {
    private static readonly byte[] BuildId = "0730-890adc2"u8.ToArray();
    private static readonly byte[] WritingMode = "horizontal-lr"u8.ToArray();
    private static readonly byte[] InMemory = "InMemory"u8.ToArray();

    /// <param name="uid">The unique id of the book, repeated in record 542.</param>
    /// <param name="imageCount">Number of image records, not counting the cover thumbnail.</param>
    /// <param name="coverIndex">Zero-based index of the cover among the image records, or null without a cover.</param>
    /// <param name="hasThumbnail">False for a cover that cannot be scaled (SVG): the cover itself serves as the thumbnail.</param>
    public static byte[] Build(Kf8Metadata metadata, uint uid, int imageCount, int? coverIndex, bool hasThumbnail) {
        var items = new List<(int Type, byte[] Value)>();

        void Text(int type, string? value) {
            if (!string.IsNullOrEmpty(value)) items.Add((type, Encoding.UTF8.GetBytes(value)));
        }

        void Number(int type, int value) => items.Add((type, new BigEndianWriter().U32(value).ToArray()));

        Text(106, metadata.Date);
        foreach (var author in metadata.Authors) Text(100, author);
        Text(101, metadata.Publisher);
        Text(103, metadata.Description);
        Text(104, metadata.Isbn);
        foreach (var subject in metadata.Subjects) Text(105, subject);
        foreach (var contributor in metadata.Contributors) Text(108, contributor);
        Text(109, metadata.Rights);
        Text(517, metadata.SeriesName);                 // the series tags of the Folio library scanner
        Text(518, metadata.SeriesNumber);

        Text(503, metadata.Title);
        Number(542, unchecked((int)uid));
        Text(524, metadata.Language);
        items.Add((525, WritingMode));
        Number(131, 0);
        Number(204, 201);
        Number(205, 2);
        Number(206, 9);
        items.Add((535, BuildId));
        Number(207, 0);

        if (coverIndex is { } cover) {
            // The thumbnail record follows the images; without one the cover image is used in its place.
            var thumbnailIndex = hasThumbnail ? imageCount : cover;
            Text(129, "kindle:embed:" + Base32.Encode(thumbnailIndex, 4));
            Number(201, cover);
            Number(202, thumbnailIndex);
        }

        Number(203, 0);
        items.Add((547, InMemory));
        Number(125, imageCount + (coverIndex is not null && hasThumbnail ? 1 : 0));

        var body = new BigEndianWriter();
        foreach (var (type, value) in items) body.U32(type).U32(8 + value.Length).Bytes(value);

        var length = 12 + body.Length;
        var padding = (4 - length % 4) % 4;
        return new BigEndianWriter().Ascii("EXTH").U32(length + padding).U32(items.Count).Bytes(body.ToArray()).Zeros(padding).ToArray();
    }
}
