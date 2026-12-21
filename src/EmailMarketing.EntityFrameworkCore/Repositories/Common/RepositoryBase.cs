using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

/// <summary>
/// Common CRUD base for aggregate repositories. Persistence providers supply
/// the four storage primitives; aggregate repositories add domain queries and
/// implement their aggregate-specific interface.
/// </summary>
public abstract class RepositoryBase<TEntity>
    where TEntity : class, IEntity
{
    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        FindByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken = default) =>
        ListAllAsync(cancellationToken);

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return AddCoreAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return UpdateCoreAsync(entity, cancellationToken);
    }

    protected abstract Task<TEntity?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    protected abstract Task<IReadOnlyList<TEntity>> ListAllAsync(
        CancellationToken cancellationToken);

    protected abstract Task AddCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken);

    protected abstract Task UpdateCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken);
}
