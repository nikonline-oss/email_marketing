using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class MailingIndexViewModel : ViewModelBase
{
    public Guid? CampaignId { get; set; }
    public List<CampaignResponse> Campaigns { get; set; } = [];
    public List<MailingResponse> Mailings { get; set; } = [];
    public Dictionary<Guid, string> CampaignNames { get; set; } = [];
}
