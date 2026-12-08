// src/Infrastructure/Scanning/Fb2Elements.cs

using System.Xml.Linq;

namespace Folio.Infrastructure.Scanning;

/// <summary>
/// Contains strictly typed FB2 XML element and attribute names to prevent hardcoding.
/// </summary>
internal static class Fb2Elements {
    private static readonly XNamespace Namespace = "http://www.gribuser.ru/xml/fictionbook/2.0";

    // Elements
    public static readonly XName Description = Namespace + "description";
    public static readonly XName TitleInfo = Namespace + "title-info";
    public static readonly XName PublishInfo = Namespace + "publish-info";
    public static readonly XName BookTitle = Namespace + "book-title";
    public static readonly XName Author = Namespace + "author";
    public static readonly XName FirstName = Namespace + "first-name";
    public static readonly XName MiddleName = Namespace + "middle-name";
    public static readonly XName LastName = Namespace + "last-name";
    public static readonly XName Genre = Namespace + "genre";
    public static readonly XName Lang = Namespace + "lang";
    public static readonly XName Sequence = Namespace + "sequence";
    public static readonly XName Date = Namespace + "date";
    public static readonly XName Year = Namespace + "year";
    public static readonly XName Isbn = Namespace + "isbn";
    public static readonly XName Coverpage = Namespace + "coverpage";
    public static readonly XName Image = Namespace + "image";
    public static readonly XName Binary = Namespace + "binary";
    public static readonly XName Annotation = Namespace + "annotation";

    // Attributes
    public const string NameAttribute = "name";
    public const string NumberAttribute = "number";
    public const string IdAttribute = "id";
}
