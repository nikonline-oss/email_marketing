using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Settings")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class SettingsController : EmailMarketingControllerBase
{
    public SettingsController(EmailMarketingApiClient api)
        : base(api)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new SettingsViewModel();

        try
        {
            model.Form = SettingsFormModel.From(await Api.GetSettingsAsync());
        }
        catch (Exception exception)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }

    [HttpPost("")]
    public async Task<IActionResult> Index(SettingsViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await Api.UpdateSettingsAsync(model.Form.ToRequest());
            return RedirectWithSuccess(
                nameof(Index),
                null,
                "Глобальные настройки сохранены и применены.");
        }
        catch (Exception exception)
        {
            ModelState.AddModelError(string.Empty, DescribeApiError(exception));
            return View(model);
        }
    }
}
