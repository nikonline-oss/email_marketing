using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemoryCampaignRepository
    : InMemoryRepositoryBase<Campaign>, ICampaignRepository
{
    public Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Campaign> result = Items.Values
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default) =>
        AddAsync(campaign, cancellationToken);

    public Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default) =>
        UpdateAsync(campaign, cancellationToken);
}
