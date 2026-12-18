using EmailMarketing.AspNetCore;
using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class MailingEditViewModel : EditViewModelBase
{
    public MailingFormModel Form { get; set; } = new();
    public List<CampaignResponse> Campaigns { get; set; } = [];
    public List<TemplateResponse> Templates { get; set; } = [];
    public List<SegmentResponse> Segments { get; set; } = [];
}
