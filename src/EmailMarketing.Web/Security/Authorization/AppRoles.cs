namespace EmailMarketing.Web.Security;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Marketer = "Marketer";
    public const string Viewer = "Viewer";
    public const string EditorRoles = Admin + "," + Marketer;

    public static readonly IReadOnlyList<string> All = [Admin, Marketer, Viewer];

    public static string Label(string role) => role switch
    {
        Admin => "Администратор",
        Marketer => "Маркетолог",
        Viewer => "Наблюдатель",
        _ => role
    };

    public static string Labels(IEnumerable<string> roles) =>
        string.Join(", ", roles.Select(Label));
}
