// Folio.Core/Domain/Collection.cs

namespace Folio.Core.Domain;

public sealed class Collection {
    public long CollectionId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public long CreatedDate { get; private set; }

    private readonly List<BookCollection> _bookCollections = [];
    public IReadOnlyCollection<BookCollection> BookCollections => _bookCollections.AsReadOnly();

    /// <summary>Required by EF Core.</summary>
    private Collection() {
    }

    public Collection(string name, string? description = null) {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        Description = description;
        CreatedDate = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // у тому ж форматі, що й AddedDate в Book
    }

    public void UpdateName(string newName) {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        Name = newName;
    }

    public void UpdateDescription(string? description) {
        Description = description;
    }
}
