using EmailMarketing.Web.Security;

namespace EmailMarketing.Web.ViewModels;

public sealed class UserIndexViewModel : ViewModelBase
{
    public List<WebUser> Users { get; set; } = [];
}
