// Folio.Formats.Mobi/MobiFormatException.cs

namespace Folio.Formats.Mobi;

/// <summary>The file is not a readable MOBI-family book (corrupt, truncated or of another format).</summary>
public class MobiFormatException(string message) : Exception(message);

/// <summary>The book is encrypted (DRM): its text cannot be read, but its metadata still can.</summary>
public sealed class MobiDrmException(int encryptionType)
    : MobiFormatException($"The book is DRM protected (encryption type {encryptionType}).") {
    public int EncryptionType { get; } = encryptionType;
}
