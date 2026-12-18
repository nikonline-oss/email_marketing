using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class ContactEditViewModel : EditViewModelBase
{
    public ContactFormModel Form { get; set; } = new();
}
