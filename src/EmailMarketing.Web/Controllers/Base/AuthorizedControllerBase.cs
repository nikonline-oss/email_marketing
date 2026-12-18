using Microsoft.AspNetCore.Authorization;

namespace EmailMarketing.Web.Controllers;

[Authorize]
public abstract class AuthorizedControllerBase : AppControllerBase
{
}
