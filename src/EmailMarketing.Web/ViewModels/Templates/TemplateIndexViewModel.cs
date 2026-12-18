using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class TemplateIndexViewModel : ViewModelBase
{
    public List<TemplateResponse> Templates { get; set; } = [];
}
