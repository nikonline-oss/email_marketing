using EmailMarketing.AspNetCore;
using EmailMarketing.Core;

namespace EmailMarketing.Web.ViewModels;

public sealed class MailingDetailsViewModel : ViewModelBase
{
    public Guid Id { get; set; }
    public DateTime? ScheduledAtLocal { get; set; }
    public string? TestEmail { get; set; }
    public string? TestName { get; set; }
    public MailingResponse? Mailing { get; set; }
    public MailingStatistics Statistics { get; set; } = new(0, 0, 0, 0, 0, 0, 0);
    public List<RecipientResponse> Recipients { get; set; } = [];
    public string? CampaignName { get; set; }
    public List<string> IncludedSegments { get; set; } = [];
    public List<string> ExcludedSegments { get; set; } = [];
}
