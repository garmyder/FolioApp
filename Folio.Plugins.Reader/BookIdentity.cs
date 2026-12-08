// Folio.Plugins.Reader/BookIdentity.cs

using System.Security.Cryptography;
using System.Text;
using Folio.Formats.Abstractions.Content;

namespace Folio.Plugins.Reader;

/// <summary>Derives a stable key of a book from its content, since the plugin API exposes no library-wide book id.</summary>
internal static class BookIdentity {
    /// <summary>Returns a short key that survives file renames, moves and re-imports of the same book.</summary>
    public static string KeyFor(BookContent book) {
        var source = $"{book.Title}\n{book.Author}\n{book.Chapters.Count}\n{book.TotalTextLength}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..16];
    }
}
