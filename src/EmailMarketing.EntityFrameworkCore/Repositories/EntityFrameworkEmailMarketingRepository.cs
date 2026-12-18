using EmailMarketing.Core;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository : IEmailMarketingRepository
{
    private readonly EmailMarketingDbContext _db;

    public EntityFrameworkEmailMarketingRepository(EmailMarketingDbContext db)
    {
        _db = db;
    }

    private async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _db.SaveChangesAsync(cancellationToken);
        _db.ChangeTracker.Clear();
    }
}
