// Folio.Formats/Shared/TextNormalizer.cs

using System.Text;
using System.Text.RegularExpressions;
using Folio.Formats.Abstractions.Content;

namespace Folio.Formats.Shared;

/// <summary>Whitespace and plain-text helpers shared by the format parsers.</summary>
internal static partial class TextNormalizer {
    /// <summary>Collapses XML whitespace only: non-breaking spaces are deliberate and must survive.</summary>
    public static string Collapse(string text) => WhitespaceRegex().Replace(text, " ");

    /// <summary>Trims whitespace at both edges of a block's inline sequence and drops emptied text runs.</summary>
    public static void TrimEdges(List<ContentInline> inlines) {
        if (inlines.Count > 0 && inlines[0] is TextRun first)
            inlines[0] = first with { Text = first.Text.TrimStart() };
        if (inlines.Count > 0 && inlines[^1] is TextRun last)
            inlines[^1] = last with { Text = last.Text.TrimEnd() };

        inlines.RemoveAll(i => i is TextRun { Text.Length: 0 });
    }

    /// <summary>Concatenated text of the inlines; line breaks become spaces.</summary>
    public static string PlainText(IEnumerable<ContentInline> inlines) {
        var builder = new StringBuilder();
        Append(builder, inlines);
        return Collapse(builder.ToString()).Trim();
    }

    private static void Append(StringBuilder builder, IEnumerable<ContentInline> inlines) {
        foreach (var inline in inlines) {
            switch (inline) {
                case TextRun t: builder.Append(t.Text); break;
                case StyledSpan s: Append(builder, s.Children); break;
                case LinkSpan l: Append(builder, l.Children); break;
                case NoteReference n: Append(builder, n.Label); break;
                case LineBreakInline: builder.Append(' '); break;
            }
        }
    }

    [GeneratedRegex(@"[ \t\r\n\f]+")]
    private static partial Regex WhitespaceRegex();
}
