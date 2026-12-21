using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public abstract class EntityFrameworkRepositoryBase<TEntity> : RepositoryBase<TEntity>
    where TEntity : class, IEntity
{
    protected EntityFrameworkRepositoryBase(EmailMarketingDbContext db)
    {
        Db = db;
    }

    protected EmailMarketingDbContext Db { get; }

    protected DbSet<TEntity> Items => Db.Set<TEntity>();

    protected async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await Db.SaveChangesAsync(cancellationToken);
        Db.ChangeTracker.Clear();
    }

    protected override Task<TEntity?> FindByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Items
            .AsNoTracking()
            .FirstOrDefaultAsync(item => EF.Property<Guid>(item, "Id") == id, cancellationToken);
    }

    protected override async Task<IReadOnlyList<TEntity>> ListAllAsync(
        CancellationToken cancellationToken)
    {
        return await Items.AsNoTracking().ToListAsync(cancellationToken);
    }

    protected override async Task AddCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken)
    {
        Items.Add(entity);
        await SaveChangesAsync(cancellationToken);
    }

    protected override async Task UpdateCoreAsync(
        TEntity entity,
        CancellationToken cancellationToken)
    {
        Items.Update(entity);
        await SaveChangesAsync(cancellationToken);
    }
}
