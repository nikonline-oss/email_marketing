using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed class EntityFrameworkCampaignRepository
    : EntityFrameworkRepositoryBase<Campaign>, ICampaignRepository
{
    public EntityFrameworkCampaignRepository(EmailMarketingDbContext db)
        : base(db)
    {
    }

    public Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public async Task<IReadOnlyList<Campaign>> ListCampaignsAsync(
        CancellationToken cancellationToken = default)
    {
        return await Items
            .AsNoTracking()
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default) =>
        AddAsync(campaign, cancellationToken);

    public Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default) =>
        UpdateAsync(campaign, cancellationToken);
}
