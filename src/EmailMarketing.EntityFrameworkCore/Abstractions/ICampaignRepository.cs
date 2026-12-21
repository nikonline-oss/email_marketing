namespace EmailMarketing.EntityFrameworkCore;

public interface ICampaignRepository
{
    Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken cancellationToken = default);

    Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default);

    Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default);
}
