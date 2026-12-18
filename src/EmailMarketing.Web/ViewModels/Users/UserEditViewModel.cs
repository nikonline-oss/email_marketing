using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class UserEditViewModel : ViewModelBase
{
    public string? UserName { get; set; }
    public UserFormModel Form { get; set; } = new();
    public bool IsEdit => !string.IsNullOrWhiteSpace(UserName);
}
