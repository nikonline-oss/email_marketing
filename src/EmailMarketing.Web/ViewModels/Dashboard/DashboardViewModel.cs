using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class DashboardViewModel : ViewModelBase
{
    public int CampaignsCount { get; set; }
    public int ContactsCount { get; set; }
    public int SegmentsCount { get; set; }
    public int TemplatesCount { get; set; }
    public int MailingsCount { get; set; }
    public int ActiveMailingsCount { get; set; }
    public List<MailingResponse> RecentMailings { get; set; } = [];
    public Dictionary<Guid, string> CampaignNames { get; set; } = [];
}
