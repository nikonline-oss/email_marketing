using EmailMarketing.Core;

namespace EmailMarketing.AspNetCore;

public sealed record CreateCampaignRequest(string Name, string? Description = null);

public sealed record UpdateCampaignRequest(string Name, string? Description, bool IsActive);

public sealed record CampaignResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static CampaignResponse From(Campaign campaign) => new(
        campaign.Id,
        campaign.Name,
        campaign.Description,
        campaign.IsActive,
        campaign.CreatedAt,
        campaign.UpdatedAt);
}
