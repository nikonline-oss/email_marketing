using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class CampaignEditViewModel : EditViewModelBase
{
    public CampaignFormModel Form { get; set; } = new();
}
