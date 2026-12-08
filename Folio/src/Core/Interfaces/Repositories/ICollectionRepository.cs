// src/Core/Interfaces/Repositories/ICollectionRepository.cs

using Folio.Contracts.DTOs;
using Folio.Core.Domain;

namespace Folio.Core.Interfaces.Repositories;

public interface ICollectionRepository : IRepository<Collection> {
    /// <summary>
    /// Returns all collections together with the number of books in each,
    /// ordered by name. Used to populate the collections list in the UI.
    /// </summary>
    Task<IReadOnlyList<CollectionDto>> GetAllWithBookCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all books belonging to the specified collection,
    /// with <see cref="Book.Authors"/> and <see cref="Book.Series"/> loaded.
    /// </summary>
    Task<IReadOnlyList<BookWithRelations>> GetBooksInCollectionAsync(long collectionId, CancellationToken ct = default);

    /// <summary>
    /// Checks whether a collection with the given name already exists (case-insensitive).
    /// </summary>
    /// <param name="excludeCollectionId">
    /// Collection ID to exclude from the check, used when renaming an existing collection.
    /// </param>
    Task<bool> ExistsByNameAsync(string name, long? excludeCollectionId = null, CancellationToken ct = default);
}
