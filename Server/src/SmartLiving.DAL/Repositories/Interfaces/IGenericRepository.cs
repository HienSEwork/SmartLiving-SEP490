using System.Linq.Expressions;

namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>CRUD shared by every repository. Changes are persisted by <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
public interface IGenericRepository<TEntity> where TEntity : class
{
    /// <summary>Finds by primary key (tracked, so it can be modified and saved).</summary>
    Task<TEntity?> GetByIdAsync(object id, CancellationToken cancellationToken);

    /// <summary>Read-only list (not tracked).</summary>
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Read-only list filtered by <paramref name="predicate"/> (not tracked).</summary>
    Task<IReadOnlyList<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken);

    Task<int> CountAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken);

    void Update(TEntity entity);

    void Remove(TEntity entity);
}
