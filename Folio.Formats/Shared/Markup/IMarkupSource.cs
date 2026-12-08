// Folio.Formats/Shared/Markup/IMarkupSource.cs

using System.Xml.Linq;
using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Shared.Markup;

/// <summary>
/// The documents and resources of a book, addressed by normalized '/'-separated paths.
/// Resources (images) are served through <see cref="IBookResources"/> by the same paths.
/// </summary>
internal interface IMarkupSource : IBookResources {
    bool Exists(string path);

    /// <summary>Reads an XHTML document, or returns null when the path is unknown.</summary>
    XDocument? ReadXml(string path);
}
