namespace EmailMarketing.Core;

public sealed class CampaignService
{
    private readonly IEmailMarketingRepository _repository;
    private readonly TimeProvider _timeProvider;

    public CampaignService(IEmailMarketingRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<Campaign> CreateAsync(
        string name,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var campaign = new Campaign
        {
            Name = TextRules.RequireName(name, "Campaign name"),
            Description = TextRules.Optional(description),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddCampaignAsync(campaign, cancellationToken);
        return campaign;
    }

    public Task<IReadOnlyList<Campaign>> ListAsync(CancellationToken cancellationToken = default) =>
        _repository.ListCampaignsAsync(cancellationToken);

    public async Task<Campaign> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _repository.GetCampaignAsync(id, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Campaign '{id}' was not found.");
    }

    public async Task<Campaign> UpdateAsync(
        Guid id,
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var campaign = await GetAsync(id, cancellationToken);
        campaign.Name = TextRules.RequireName(name, "Campaign name");
        campaign.Description = TextRules.Optional(description);
        campaign.IsActive = isActive;
        campaign.UpdatedAt = _timeProvider.GetUtcNow();

        await _repository.UpdateCampaignAsync(campaign, cancellationToken);
        return campaign;
    }

    public async Task<Campaign> GetOrCreateDefaultAsync(CancellationToken cancellationToken = default)
    {
        var campaigns = await _repository.ListCampaignsAsync(cancellationToken);
        var active = campaigns
            .Where(item => item.IsActive)
            .OrderBy(item => item.CreatedAt)
            .FirstOrDefault();

        return active ?? await CreateAsync("Default campaign", null, cancellationToken);
    }
}
