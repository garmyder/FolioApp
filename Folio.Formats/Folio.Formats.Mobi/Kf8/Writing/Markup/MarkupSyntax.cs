// Folio.Formats.Mobi/Kf8/Writing/Markup/MarkupSyntax.cs

using System.Text.RegularExpressions;

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>
/// The text-level syntax of XHTML that the KF8 transformation relies on. Documents are not parsed into a tree:
/// the markup is scanned for tags and everything else (whitespace, entities, comments, quoting) is kept exactly as written.
/// </summary>
internal static partial class MarkupSyntax {
    /// <summary>The elements that receive an <c>aid</c> attribute (<c>body</c> always does); all other elements are left alone.</summary>
    public static readonly HashSet<string> AidElements = new(StringComparer.OrdinalIgnoreCase) {
        "a", "article", "aside", "b", "blockquote", "div", "em", "figcaption", "figure", "footer", "h1", "h2", "h3", "h4", "h5", "h6",
        "header", "i", "img", "li", "nav", "ol", "p", "section", "span", "strong", "table", "td", "th", "tr", "ul"
    };

    /// <summary>
    /// A comment, CDATA section, processing instruction or declaration (no <c>name</c> group), or a tag:
    /// <c>close</c> is "/" for an end tag, <c>attributes</c> is the text after the name, <c>self</c> is "/" for an empty-element tag.
    /// </summary>
    [GeneratedRegex("""<!--.*?-->|<!\[CDATA\[.*?\]\]>|<\?.*?\?>|<![^>]*>|<(?<close>/?)(?<name>[A-Za-z][^\s/>]*)(?<attributes>(?:[^>"']|"[^"]*"|'[^']*')*?)(?<self>/?)>""", RegexOptions.Singleline)]
    public static partial Regex Tag();

    /// <summary>The opening tag of the body element.</summary>
    [GeneratedRegex(@"<body\b[^>]*>", RegexOptions.IgnoreCase)]
    public static partial Regex BodyStart();

    /// <summary>An href attribute: leading whitespace in group 1, the value in group 2 (double quotes) or 3 (single quotes).</summary>
    [GeneratedRegex("""(\s+)href\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    public static partial Regex Href();

    /// <summary>A src attribute, shaped like <see cref="Href"/>.</summary>
    [GeneratedRegex("""(\s+)src\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    public static partial Regex Src();

    [GeneratedRegex("""\sid\s*=\s*(?:"([^"]*)"|'([^']*)')""")]
    public static partial Regex Id();

    [GeneratedRegex("""\sname\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    public static partial Regex Name();

    /// <summary>A value that starts with a URL scheme (http:, mailto:, ...) and so does not point into the book.</summary>
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9+.-]*:")]
    private static partial Regex Scheme();

    public static bool IsExternal(string value) => Scheme().IsMatch(value);

    /// <summary>The value of an attribute match: whichever of the two quoted groups matched.</summary>
    public static string ValueOf(Match match, int doubleQuoted = 2) =>
        match.Groups[doubleQuoted].Success ? match.Groups[doubleQuoted].Value : match.Groups[doubleQuoted + 1].Value;
}
