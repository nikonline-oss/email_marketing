using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Campaigns.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Campaigns
            .AsNoTracking()
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        _db.Campaigns.Add(campaign);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        _db.Campaigns.Update(campaign);
        await SaveChangesAsync(cancellationToken);
    }
}
