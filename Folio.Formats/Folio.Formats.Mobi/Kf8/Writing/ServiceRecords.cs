// Folio.Formats.Mobi/Kf8/Writing/ServiceRecords.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The small fixed records of a KF8 file: FDST, FLIS, FCIS, DATP, the empty record after the text and the end marker.</summary>
internal static class ServiceRecords {
    public static readonly byte[] Empty = [0, 0];
    public static readonly byte[] EndOfFile = Convert.FromHexString("E98E0D0A");

    public static readonly byte[] Flis = Convert.FromHexString("464C4953000000080041000000000000FFFFFFFF000100030000000300000001FFFFFFFF");
    public static readonly byte[] Datp = Convert.FromHexString("444154500000000D010400040200000619000000000000016D02460266000000");

    /// <summary>FDST: the (start, end) text offsets of every flow.</summary>
    public static byte[] Fdst(IReadOnlyList<int> flowLengths) {
        var writer = new BigEndianWriter().Ascii("FDST").U32(12).U32(flowLengths.Count);

        var start = 0;
        foreach (var length in flowLengths) {
            writer.U32(start).U32(start + length);
            start += length;
        }

        return writer.ToArray();
    }

    /// <summary>FCIS: its length is 36 + 8 per flow, each flow adds a (0, length - 12) pair; verified for one and two flows.</summary>
    public static byte[] Fcis(int textLength, int flowCount) {
        var length = 36 + 8 * flowCount;
        var writer = new BigEndianWriter().Ascii("FCIS").U32(0x14).U32(0x10).U32(flowCount).U32(0).U32(textLength);

        for (var i = 0; i < flowCount; i++) writer.U32(0).U32(length - 12);

        return writer.U32(8).U16(1).U16(1).U32(0).ToArray();
    }
}
