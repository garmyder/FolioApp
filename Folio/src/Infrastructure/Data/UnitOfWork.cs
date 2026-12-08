// src/Infrastructure/Data/UnitOfWork.cs

using Folio.Core.Interfaces;
using Folio.Core.Interfaces.Repositories;
using Folio.Infrastructure.Repositories;

namespace Folio.Infrastructure.Data;

internal sealed class UnitOfWork : IUnitOfWork {
    private readonly LibraryDbContext _db;

    public IAuthorRepository Authors { get; }
    public IBookRepository Books { get; }
    public ICollectionRepository Collections { get; }
    public IGenreRepository Genres { get; }

    public UnitOfWork(LibraryDbContext db) {
        _db = db;
        Authors = new AuthorRepository(db);
        Books = new BookRepository(db);
        Collections = new CollectionRepository(db);
        Genres = new GenreRepository(db);
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);

    public ValueTask DisposeAsync() => _db.DisposeAsync();
}
