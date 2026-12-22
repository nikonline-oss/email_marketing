using EmailMarketing.Core;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Campaigns")]
public sealed class CampaignsController : EmailMarketingControllerBase
{
    public CampaignsController(EmailMarketingApiClient client)
        : base(client)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new CampaignIndexViewModel();

        try
        {
            model.Campaigns = await Client.GetCampaignsAsync(HttpContext.RequestAborted);
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeError(exception);
        }

        return View(model);
    }

    [HttpGet("Edit/{id:guid?}")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Edit(Guid? id)
    {
        var model = new CampaignEditViewModel { Id = id };

        if (id is null)
        {
            return View(model);
        }

        try
        {
            var campaign = await Client.GetCampaignAsync(id.Value, HttpContext.RequestAborted);
            model.Form = new CampaignFormModel
            {
                Name = campaign.Name,
                Description = campaign.Description,
                IsActive = campaign.IsActive
            };
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeError(exception);
        }

        return View(model);
    }

    [HttpPost("Edit/{id:guid?}")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Edit(Guid? id, CampaignEditViewModel model)
    {
        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var cancellationToken = HttpContext.RequestAborted;

            if (id is null)
            {
                await Client.CreateCampaignAsync(
                    new CreateCampaignRequest(model.Form.Name, model.Form.Description),
                    cancellationToken);
            }
            else
            {
                await Client.UpdateCampaignAsync(
                    id.Value,
                    new UpdateCampaignRequest(model.Form.Name, model.Form.Description, model.Form.IsActive),
                    cancellationToken);
            }

            return RedirectWithSuccess(nameof(Index), null, "Кампания сохранена.");
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeError(exception));
            return View(model);
        }
    }
}
