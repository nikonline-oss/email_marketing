namespace EmailMarketing.Web.Models;

public sealed class UserFormModel
{
    public string UserName { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];
}
