using EmailMarketing.Web.Models;

namespace EmailMarketing.Web.ViewModels;

public sealed class LoginViewModel
{
    public LoginFormModel Form { get; set; } = new();
    public string? ReturnUrl { get; set; }
}
