// Folio.Core/Interfaces/Repositories/IRepository.cs

namespace Folio.Core.Interfaces.Repositories;

public interface IRepository<T> where T : class {
    Task<T?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Delete(T entity);
}
