// src/Infrastructure/Scanning/Writers/Fb2CoverWriter.cs

using System.IO;
using System.Text;
using System.Xml.Linq;
using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Scanning.Writers;

/// <summary>
/// Updates a book's cover image: rewrites &lt;title-info&gt;'s &lt;coverpage&gt; reference
/// and the corresponding root-level &lt;binary&gt; block, preserving every other byte of
/// the file. Applied as two independent passes (title-info, then the binary block) so
/// each can reuse Fb2ByteSplicer/Fb2TitleInfoFragment/Fb2BinaryBlockLocator as-is.
/// </summary>
internal sealed class Fb2CoverWriter(IEncodingDetector encodingDetector) {
    private const string CoverBinaryId = "cover";
    private static readonly XNamespace XLinkNs = "http://www.w3.org/1999/xlink";

    public async Task<byte[]> BuildUpdatedDocumentAsync(
        string sourcePath, byte[] imageBytes, string mimeType, CancellationToken ct = default) {
        var encoding = encodingDetector.DetectFile(sourcePath);
        var rawBytes = await File.ReadAllBytesAsync(sourcePath, ct);
        var fullText = encoding.GetString(rawBytes);

        var afterCoverpage = UpdateCoverpageReference(rawBytes, fullText, encoding);

        // Re-decode the result — byte layout shifted after the first splice, so the binary
        // block must be located fresh against the updated text, not the original.
        var textAfterCoverpage = encoding.GetString(afterCoverpage);
        return UpdateBinaryBlock(afterCoverpage, textAfterCoverpage, encoding, imageBytes, mimeType);
    }

    private static byte[] UpdateCoverpageReference(byte[] rawBytes, string fullText, Encoding encoding) {
        var slice = Fb2TitleInfoFragment.ExtractSlice(fullText)
                    ?? throw new InvalidOperationException("The file has no <title-info> block to update.");
        var titleInfo = Fb2TitleInfoFragment.Parse(fullText, slice);

        var coverpage = titleInfo.Element(Fb2Elements.Coverpage);
        if (coverpage is null) {
            coverpage = new XElement(Fb2Elements.Coverpage);
            titleInfo.Add(coverpage);
        }

        var image = coverpage.Element(Fb2Elements.Image) ?? new XElement(Fb2Elements.Image);
        image.SetAttributeValue(XLinkNs + "href", $"#{CoverBinaryId}");
        if (image.Parent is null) coverpage.Add(image);

        var updatedSliceBytes = encoding.GetBytes(Fb2TitleInfoFragment.Serialize(titleInfo));
        return Fb2ByteSplicer.Splice(rawBytes, fullText, encoding, slice.Start, slice.End, updatedSliceBytes);
    }

    private static byte[] UpdateBinaryBlock(
        byte[] rawBytes, string fullText, Encoding encoding, byte[] imageBytes, string mimeType) {
        var base64 = Convert.ToBase64String(imageBytes);
        var newBlock = $"<binary id=\"{CoverBinaryId}\" content-type=\"{mimeType}\">{base64}</binary>";
        var newBlockBytes = encoding.GetBytes(newBlock);

        var existing = Fb2BinaryBlockLocator.Find(fullText, CoverBinaryId);
        if (existing is { } span)
            return Fb2ByteSplicer.Splice(rawBytes, fullText, encoding, span.TagStart, span.BlockEnd, newBlockBytes);

        // No existing binary with this id — insert a fresh block right before </FictionBook>.
        var insertAt = fullText.LastIndexOf("</FictionBook>", StringComparison.OrdinalIgnoreCase);
        if (insertAt < 0)
            throw new InvalidOperationException("The file has no </FictionBook> closing tag to insert the cover into.");

        return Fb2ByteSplicer.Splice(rawBytes, fullText, encoding, insertAt, insertAt, newBlockBytes);
    }
}
