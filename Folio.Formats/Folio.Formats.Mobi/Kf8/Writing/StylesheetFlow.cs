// Folio.Formats.Mobi/Kf8/Writing/StylesheetFlow.cs

using System.Text;

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>The style sheet flow: all style sheets of the book in one piece, which is how kindling stores them.</summary>
internal static class StylesheetFlow {
    /// <param name="sheets">The text of every style sheet in manifest order.</param>
    /// <returns>The sheets joined by a newline; empty when the book has none.</returns>
    public static byte[] Build(IReadOnlyList<string> sheets) => Encoding.UTF8.GetBytes(string.Join('\n', sheets));
}
