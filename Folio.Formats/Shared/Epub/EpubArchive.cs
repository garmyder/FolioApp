// Folio.Formats/Shared/Epub/EpubArchive.cs

using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Folio.Formats.Shared.Markup;
using static Folio.Formats.Shared.XmlHelpers;

namespace Folio.Formats.Shared.Epub;

/// <summary>
/// An EPUB container shared by the metadata and the content reader: entry lookup, XML loading and the package location.
/// </summary>
internal sealed class EpubArchive : IMarkupSource, IDisposable {
    private readonly ZipArchive _zip;
    private readonly Dictionary<string, ZipArchiveEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    private EpubArchive(Stream stream, bool leaveOpen) {
        _zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen);

        foreach (var entry in _zip.Entries) {
            if (entry.FullName.EndsWith('/')) continue;
            _entries[entry.FullName.Replace('\\', '/').TrimStart('/')] = entry;
        }
    }

    /// <summary>
    /// Reads straight from the given stream without copying it, so the cost does not depend on the size of the book.
    /// The stream must outlive the archive: for short-lived use such as metadata extraction.
    /// </summary>
    public static EpubArchive Over(Stream content) => new(content, leaveOpen: true);

    /// <summary>
    /// Copies the stream into memory: the host releases the stream right after reading,
    /// while resources are read from the archive lazily, long afterwards.
    /// </summary>
    public static EpubArchive OpenCopy(Stream content) {
        var copy = new MemoryStream();
        content.CopyTo(copy);
        copy.Position = 0;
        return new EpubArchive(copy, leaveOpen: false);
    }

    public void Dispose() => _zip.Dispose();

    public bool Exists(string path) => _entries.ContainsKey(path);

    /// <summary>Returns the path of the package (OPF) document declared in META-INF/container.xml.</summary>
    public string FindPackagePath() {
        var rootFile = ReadXml("META-INF/container.xml")?.Descendants().FirstOrDefault(e => Local(e) == "rootfile");
        var declared = rootFile?.Attribute("full-path")?.Value;
        if (declared is not null && Exists(declared)) return declared;

        return _entries.Keys.FirstOrDefault(k => k.EndsWith(".opf", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidDataException("The EPUB has no package document.");
    }

    /// <summary>Reads an entry fully; returns null when it is missing or larger than <paramref name="maxLength"/>.</summary>
    public byte[]? ReadBytes(string path, long maxLength = long.MaxValue) {
        if (!_entries.TryGetValue(path, out var entry) || entry.Length > maxLength) return null;

        // ZipArchive is not thread-safe.
        lock (_gate) {
            using var stream = entry.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
    }

    /// <summary>Resources (images) are addressed by their normalized archive path.</summary>
    public byte[]? GetResource(string id) => ReadBytes(id);

    /// <summary>
    /// Reads an entry as text exactly as it is stored: a byte order mark selects the encoding, UTF-8 is the default.
    /// Returns null when the entry is missing.
    /// </summary>
    public string? ReadText(string path) {
        var bytes = ReadBytes(path);
        if (bytes is null) return null;

        using var textReader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return textReader.ReadToEnd();
    }

    /// <summary>Reads an XML/XHTML document; common defects (HTML named entities, bare ampersands, illegal characters) are repaired first.</summary>
    public XDocument? ReadXml(string path) => ReadText(path) is { } text ? XmlDocuments.Parse(text) : null;
}
