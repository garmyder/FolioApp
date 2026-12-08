// Folio.Formats.Mobi/Text/MobiText.cs

using System;
using System.Text;

namespace Folio.Formats.Mobi.Text;

/// <summary>Decodes MOBI text bytes using the code page declared by the book.</summary>
internal static class MobiText {
    private static readonly UTF8Encoding StrictUtf8 = new(false, throwOnInvalidBytes: true);
    private static readonly Encoding Windows1252;

    static MobiText() {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Windows1252 = Encoding.GetEncoding(1252);
    }

    public static string Decode(ReadOnlySpan<byte> bytes, int codepage) {
        if (codepage == 65001) {
            try {
                return StrictUtf8.GetString(bytes);
            } catch (DecoderFallbackException) {
                // Mislabelled file: cp1252 never fails, so it is a safe fallback.
            }
        } else if (codepage is not (0 or 1252)) {
            try {
                return Encoding.GetEncoding(codepage).GetString(bytes);
            } catch (ArgumentException) {
                // Unknown code page: fall through to cp1252.
            }
        }

        return Windows1252.GetString(bytes);
    }
}
