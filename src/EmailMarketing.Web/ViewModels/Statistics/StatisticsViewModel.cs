using EmailMarketing.AspNetCore;
using EmailMarketing.Core;
using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class StatisticsViewModel : ViewModelBase
{
    public Guid? CampaignId { get; set; }
    public List<CampaignResponse> Campaigns { get; set; } = [];
    public List<MailingStatRow> Rows { get; set; } = [];
    public List<CampaignStatRow> CampaignRows { get; set; } = [];
    public MailingStatistics Totals { get; set; } = new(0, 0, 0, 0, 0, 0, 0);
}
