using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class CampaignIndexViewModel : ViewModelBase
{
    public List<CampaignResponse> Campaigns { get; set; } = [];
}
