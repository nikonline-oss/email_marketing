using System.Security.Claims;

namespace EmailMarketing.Web.Security;

public static class RoleAccess
{
    public static bool CanEdit(ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.Admin) || user.IsInRole(AppRoles.Marketer);

    public static bool IsAdmin(ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.Admin);

    public static string PrimaryRoleLabel(ClaimsPrincipal user) =>
        AppRoles.Labels(AppRoles.All.Where(user.IsInRole));
}
