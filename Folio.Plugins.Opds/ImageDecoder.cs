// Folio.Plugins.Opds/ImageDecoder.cs

using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Folio.Plugins.Opds;

internal static class ImageDecoder {
    // Covers are shown small; decoding them at full size would only waste memory.
    private const int MaxDecodedHeight = 600;

    /// <summary>
    /// Decodes image bytes into a frozen bitmap, which may be created on a worker thread and shown on the UI thread.
    /// Returns null when the data is not a supported image.
    /// </summary>
    public static ImageSource? Decode(byte[] data) {
        try {
            using var stream = new MemoryStream(data);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelHeight = MaxDecodedHeight;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        } catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException) {
            return null;
        }
    }
}
