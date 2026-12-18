using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.ViewModels;

public sealed class ContactIndexViewModel : ViewModelBase
{
    public List<ContactResponse> Contacts { get; set; } = [];
}
