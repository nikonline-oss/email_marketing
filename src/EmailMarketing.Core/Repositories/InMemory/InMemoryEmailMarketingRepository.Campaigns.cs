namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _campaigns.TryGetValue(id, out var campaign);
            return Task.FromResult(campaign);
        }
    }

    public Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Campaign> result = _campaigns.Values
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _campaigns[campaign.Id] = campaign;
        }

        return Task.CompletedTask;
    }

    public Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _campaigns[campaign.Id] = campaign;
        }

        return Task.CompletedTask;
    }
}
