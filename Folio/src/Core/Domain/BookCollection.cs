// Folio.Core/Domain/BookCollection.cs

namespace Folio.Core.Domain;

public sealed class BookCollection {
    public long BookId { get; private set; }
    public Book Book { get; private set; } = null!;

    public long CollectionId { get; private set; }
    public Collection Collection { get; private set; } = null!;

    /// <summary>Required by EF Core.</summary>
    private BookCollection() {
    }

    public BookCollection(long bookId, long collectionId) {
        BookId = bookId;
        CollectionId = collectionId;
    }

    public BookCollection(long bookId, long collectionId, Book book, Collection collection) {
        BookId = bookId;
        CollectionId = collectionId;
        Book = book;
        Collection = collection;
    }
}
