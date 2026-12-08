// Folio.Core/Domain/Book.cs

using Folio.Contracts.DTOs;
using Folio.Formats.Abstractions;

namespace Folio.Core.Domain;

public sealed class Book : ILibraryItem {
    public long BookId { get; private set; }
    public string Title { get; private set; } = null!;
    public string FilePath { get; set; } = null!;
    public long AddedDate { get; private set; }
    public bool Read { get; set; }
    public FormatId Format { get; private set; }
    public BookRating? Rate { get; set; }

    public long? SeriesId { get; private set; }
    public string? SeriesNumber { get; private set; }
    public long? LanguageId { get; private set; }
    public string? Annotation { get; private set; }
    public BookCover CoverInfo { get; private set; } = null!;
    public string? Published { get; private set; }

    // Navigation properties
    public Language? Language { get; private set; }
    public Series? Series { get; private set; }
    public ICollection<Author> Authors { get; private set; } = [];
    public ICollection<Tag> Tags { get; private set; } = [];

    private readonly List<BookCollection> _bookCollections = [];
    public IReadOnlyCollection<BookCollection> BookCollections => _bookCollections.AsReadOnly();

    private readonly List<BookGenre> _genres = [];
    public IReadOnlyCollection<BookGenre> Genres => _genres.AsReadOnly();

    public string Name => Title;
    public LibraryItemType Type => LibraryItemType.Book;
    public string? FileHash { get; private set; }

    private Book() {
    }

    public Book(
        string title,
        string filePath,
        long addedDate,
        FormatId format,
        bool read = false,
        long? seriesId = null,
        string? seriesNumber = null,
        long? languageId = null,
        string? annotation = null,
        byte[]? cover = null,
        string? published = null,
        BookRating? rate = null) {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        Title = title;
        FilePath = filePath;
        AddedDate = addedDate;
        Format = format;
        Read = read;
        SeriesId = seriesId;
        SeriesNumber = seriesNumber;
        LanguageId = languageId;
        Annotation = annotation;
        CoverInfo = new BookCover(cover);
        Published = published;
        Rate = rate;
    }

    /// <summary>
    /// Updates the collection of genres associated with this book.
    /// </summary>
    public void UpdateGenres(IEnumerable<Genre> genres) {
        _genres.Clear();
        foreach (var genre in genres) {
            _genres.Add(new BookGenre(BookId, genre.GenreId, this, genre));
        }
    }

    /// <summary>
    /// Replaces the current author associations with the given set. Requires Authors
    /// to be eagerly loaded (e.g. via .Include(b => b.Authors)) — otherwise EF cannot
    /// detect and remove stale associations, only add new ones.
    /// </summary>
    public void UpdateAuthors(IEnumerable<Author> authors) {
        Authors.Clear();
        foreach (var author in authors)
            Authors.Add(author);
    }

    public void MarkAsRead() => Read = true;
    public void MarkAsUnread() => Read = false;

    public void SetRate(BookRating rate) {
        if (!Enum.IsDefined(rate))
            throw new ArgumentOutOfRangeException(nameof(rate));
        Rate = rate;
    }

    public void ClearRate() => Rate = null;

    public void UpdateFromScan(
        string title, string? annotation, string? published, string fileHash,
        long? seriesId, string? seriesNumber, long? languageId) {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Title = title;
        Annotation = annotation;
        Published = published;
        FileHash = fileHash;
        SeriesId = seriesId;
        SeriesNumber = seriesNumber;
        LanguageId = languageId;
    }

    public void SetFileHash(string hash) => FileHash = hash;

    public void AddToCollection(long collectionId) {
        if (_bookCollections.All(bc => bc.CollectionId != collectionId)) {
            _bookCollections.Add(new BookCollection(BookId, collectionId));
        }
    }

    public void RemoveFromCollection(long collectionId) {
        var existing = _bookCollections.FirstOrDefault(bc => bc.CollectionId == collectionId);
        if (existing != null) {
            _bookCollections.Remove(existing);
        }
    }
}
