using EmailMarketing.Core;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Templates")]
public sealed class TemplatesController : EmailMarketingControllerBase
{
    public TemplatesController(EmailMarketingApiClient client)
        : base(client)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new TemplateIndexViewModel();

        try
        {
            model.Templates = await Client.GetTemplatesAsync(HttpContext.RequestAborted);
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
        var model = new TemplateEditViewModel { Id = id };

        if (id is null)
        {
            return View(model);
        }

        try
        {
            var template = await Client.GetTemplateAsync(id.Value, HttpContext.RequestAborted);
            model.Form = new TemplateFormModel
            {
                Name = template.Name,
                Subject = template.Subject,
                HtmlBody = template.HtmlBody,
                TextBody = template.TextBody,
                Description = template.Description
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
    public async Task<IActionResult> Edit(Guid? id, TemplateEditViewModel model)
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
                await Client.CreateTemplateAsync(
                    new CreateTemplateRequest(
                        model.Form.Name,
                        model.Form.Subject,
                        model.Form.HtmlBody,
                        model.Form.TextBody,
                        model.Form.Description),
                    cancellationToken);
            }
            else
            {
                await Client.UpdateTemplateAsync(
                    id.Value,
                    new UpdateTemplateRequest(
                        model.Form.Name,
                        model.Form.Subject,
                        model.Form.HtmlBody,
                        model.Form.TextBody,
                        model.Form.Description),
                    cancellationToken);
            }

            return RedirectWithSuccess(nameof(Index), null, "Шаблон сохранён.");
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeError(exception));
            return View(model);
        }
    }
}
