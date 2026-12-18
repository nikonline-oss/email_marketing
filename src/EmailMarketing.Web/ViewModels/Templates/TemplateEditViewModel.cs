using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class TemplateEditViewModel : EditViewModelBase
{
    public TemplateFormModel Form { get; set; } = new();
}
