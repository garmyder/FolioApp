// Folio.Formats.Mobi/Kf8/Writing/Markup/MarkupTransformer.cs

using System.Text;
using System.Text.RegularExpressions;
using Folio.Formats.Shared;

namespace Folio.Formats.Mobi.Kf8.Writing.Markup;

/// <summary>
/// Turns XHTML documents into the form KF8 stores: every document is cut into a skeleton and a fragment, linkable elements get
/// <c>aid</c> attributes (one counter for the whole book), links into the book and images get KF8 references
/// and links to style sheets point at the merged style sheet flow.
/// </summary>
internal sealed class MarkupTransformer(MarkupResources resources, IReadOnlySet<string> documentPaths) {
    /// <summary>
    /// Stands in for a link target that is not known yet. The finished reference has exactly the same length,
    /// so offsets inside the fragment stay valid when the placeholder is replaced.
    /// </summary>
    public const string LinkPlaceholder = "kindle:pos:fid:0000:off:0000000000";

    private const string StylesheetFlow = "kindle:flow:0001?mime=text/css";

    private int _nextAid;

    public TransformedDocument Transform(string path, string text) {
        var (head, bodyTag, inner, tail) = SplitBody(path, text);

        var bodyAid = Base32.Encode(_nextAid++);
        var prefix = RewriteStylesheetLinks(head, path) + bodyTag[..^1] + $" aid=\"{bodyAid}\">";
        if (bodyTag.EndsWith("/>", StringComparison.Ordinal)) {          // <body/>: an empty body that gets a closing tag
            prefix = RewriteStylesheetLinks(head, path) + bodyTag[..^2].TrimEnd() + $" aid=\"{bodyAid}\">";
            tail = "</body>" + tail;
        }

        var (fragment, anchors, links) = TransformBody(path, inner);
        return new TransformedDocument(path, prefix + tail, Encoding.UTF8.GetByteCount(prefix), fragment, bodyAid, anchors, links);
    }

    private static (string Head, string BodyTag, string Inner, string Tail) SplitBody(string path, string text) {
        var start = MarkupSyntax.BodyStart().Match(text);
        if (!start.Success) throw new InvalidDataException($"The document '{path}' has no body element.");

        var head = text[..start.Index];
        var innerStart = start.Index + start.Length;
        if (start.Value.EndsWith("/>", StringComparison.Ordinal)) return (head, start.Value, string.Empty, text[innerStart..]);

        var end = text.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        if (end < innerStart) end = text.Length;                           // no closing tag

        return (head, start.Value, text[innerStart..end], text[end..]);
    }

    /// <summary>Points every link to a style sheet of the book at the merged style sheet flow; the other attributes stay as they are.</summary>
    private string RewriteStylesheetLinks(string head, string path) =>
        MarkupSyntax.Tag().Replace(head, tag => {
            if (!tag.Groups["name"].Success || tag.Groups["close"].Length > 0 || !tag.Groups["name"].ValueSpan.Equals("link", StringComparison.OrdinalIgnoreCase))
                return tag.Value;

            var attributes = MarkupSyntax.Href().Replace(tag.Groups["attributes"].Value, href => {
                var value = MarkupSyntax.ValueOf(href);
                if (value.Length == 0 || MarkupSyntax.IsExternal(value) || !resources.Stylesheets.Contains(ArchivePaths.Resolve(path, value)))
                    return href.Value;

                return href.Groups[1].Value + $"href=\"{StylesheetFlow}\"";
            });

            return "<" + tag.Groups["name"].Value + attributes + tag.Groups["self"].Value + ">";
        });

    private (string Fragment, Dictionary<string, int> Anchors, List<LinkSite> Links) TransformBody(string path, string inner) {
        var output = new StringBuilder(inner.Length + inner.Length / 8);
        var anchors = new Dictionary<string, int>(StringComparer.Ordinal);
        var links = new List<LinkSite>();
        var bytes = 0;
        var position = 0;

        void Append(ReadOnlySpan<char> piece) {
            output.Append(piece);
            bytes += Encoding.UTF8.GetByteCount(piece);
        }

        foreach (Match match in MarkupSyntax.Tag().Matches(inner)) {
            Append(inner.AsSpan(position, match.Index - position));
            position = match.Index + match.Length;

            // Comments, declarations and end tags are copied unchanged.
            if (!match.Groups["name"].Success || match.Groups["close"].Length > 0) {
                Append(match.ValueSpan);
                continue;
            }

            var name = match.Groups["name"].Value;
            var attributes = match.Groups["attributes"].Value;
            RegisterAnchors(attributes, anchors, bytes);

            (string Path, string? Anchor)? target = null;
            if (name.Equals("a", StringComparison.OrdinalIgnoreCase)) attributes = RewriteLink(path, attributes, ref target);
            else if (name.Equals("img", StringComparison.OrdinalIgnoreCase)) attributes = RewriteImage(path, attributes);

            var aid = MarkupSyntax.AidElements.Contains(name) ? $" aid=\"{Base32.Encode(_nextAid++)}\"" : string.Empty;
            var tag = "<" + name + attributes + aid + match.Groups["self"].Value + ">";

            if (target is { } link) links.Add(new LinkSite(output.Length + tag.IndexOf(LinkPlaceholder, StringComparison.Ordinal), link.Path, link.Anchor));
            Append(tag);
        }

        Append(inner.AsSpan(position));
        return (output.ToString(), anchors, links);
    }

    /// <summary>An element can be linked to by its id, and by its name (the first one of a value wins).</summary>
    private static void RegisterAnchors(string attributes, Dictionary<string, int> anchors, int offset) {
        foreach (var attribute in new[] { MarkupSyntax.Id().Match(attributes), MarkupSyntax.Name().Match(attributes) })
            if (attribute.Success) anchors.TryAdd(MarkupSyntax.ValueOf(attribute, 1), offset);
    }

    /// <summary>A link into the book becomes a placeholder; links outside the book, empty ones and links to unknown files stay as they are.</summary>
    private string RewriteLink(string path, string attributes, ref (string Path, string? Anchor)? target) {
        (string, string?)? found = null;

        var rewritten = MarkupSyntax.Href().Replace(attributes, href => {
            var value = MarkupSyntax.ValueOf(href);
            if (value.Length == 0 || MarkupSyntax.IsExternal(value)) return href.Value;

            var (targetPath, anchor) = ArchivePaths.ResolveHref(path, value);
            if (!documentPaths.Contains(targetPath)) return href.Value;

            found = (targetPath, anchor);
            return href.Groups[1].Value + $"href=\"{LinkPlaceholder}\"";
        }, 1);

        if (found is { } link) target = link;
        return rewritten;
    }

    private string RewriteImage(string path, string attributes) =>
        MarkupSyntax.Src().Replace(attributes, src => {
            var value = MarkupSyntax.ValueOf(src);
            if (value.Length == 0 || MarkupSyntax.IsExternal(value)) return src.Value;

            return resources.ImageNumbers.TryGetValue(ArchivePaths.Resolve(path, value), out var number)
                ? src.Groups[1].Value + $"src=\"kindle:embed:{Base32.Encode(number, 4)}?mime=image/jpg\""
                : src.Value;
        }, 1);
}
