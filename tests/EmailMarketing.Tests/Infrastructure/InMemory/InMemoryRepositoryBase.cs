using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public abstract class InMemoryRepositoryBase<TEntity> : RepositoryBase<TEntity>
    where TEntity : class, IEntity
{
    protected object Sync { get; } = new();

    protected Dictionary<Guid, TEntity> Items { get; } = new();

    protected override Task<TEntity?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        lock (Sync)
        {
            Items.TryGetValue(id, out var entity);
            return Task.FromResult(entity);
        }
    }

    protected override Task<IReadOnlyList<TEntity>> ListAllAsync(
        CancellationToken cancellationToken)
    {
        lock (Sync)
        {
            IReadOnlyList<TEntity> result = Items.Values.ToList();
            return Task.FromResult(result);
        }
    }

    protected override Task AddCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken)
    {
        lock (Sync)
        {
            Items[entity.Id] = entity;
        }

        return Task.CompletedTask;
    }

    protected override Task UpdateCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken)
    {
        lock (Sync)
        {
            Items[entity.Id] = entity;
        }

        return Task.CompletedTask;
    }
}
