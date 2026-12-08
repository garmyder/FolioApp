// src/Core/Interfaces/IUnitOfWork.cs

using Folio.Core.Interfaces.Repositories;

namespace Folio.Core.Interfaces;

public interface IUnitOfWork : IAsyncDisposable {
    IAuthorRepository Authors { get; }
    IBookRepository Books { get; }
    ICollectionRepository Collections { get; }
    IGenreRepository Genres { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
