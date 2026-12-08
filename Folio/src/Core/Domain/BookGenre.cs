// Folio.Core/Domain/BookGenre.cs

namespace Folio.Core.Domain;

/// <summary>
/// Join entity representing the many-to-many relationship between books and genres.
/// </summary>
public sealed class BookGenre {
    public long BookId { get; private set; }
    public long GenreId { get; private set; }

    public Book Book { get; private set; } = null!;
    public Genre Genre { get; private set; } = null!;

    /// <summary>Required by EF Core.</summary>
    private BookGenre() {
    }

    public BookGenre(long bookId, long genreId) {
        BookId = bookId;
        GenreId = genreId;
    }

    public BookGenre(long bookId, long genreId, Book book, Genre genre) {
        BookId = bookId;
        GenreId = genreId;
        Book = book;
        Genre = genre;
    }
}
