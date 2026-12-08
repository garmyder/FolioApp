// src/Core/Domain/BookCover.cs

namespace Folio.Core.Domain;

/// <summary>
/// Table-split companion for <see cref="Book"/>, mapped to the same "Books" table
/// via a shared primary key. Keeps the (potentially large) cover blob out of routine
/// Book queries — it is only fetched when explicitly Include()'d.
/// </summary>
public sealed class BookCover {
    public long BookId { get; private set; }
    public byte[]? Cover { get; private set; }

    /// <summary>Required by EF Core.</summary>
    private BookCover() {
    }

    public BookCover(byte[]? cover) => Cover = cover;

    public void UpdateCover(byte[]? cover) => Cover = cover;
}
