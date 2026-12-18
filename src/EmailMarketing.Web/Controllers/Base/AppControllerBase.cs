using EmailMarketing.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

public abstract class AppControllerBase : Controller
{
    protected bool CanEdit => RoleAccess.CanEdit(User);

    protected bool IsAdmin => RoleAccess.IsAdmin(User);

    protected IActionResult RedirectWithSuccess(string action, object? routeValues, string message)
    {
        TempData["Success"] = message;
        return RedirectToAction(action, routeValues);
    }

    protected IActionResult RedirectWithError(string action, object? routeValues, string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(action, routeValues);
    }
}
