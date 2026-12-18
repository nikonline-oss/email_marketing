using EmailMarketing.AspNetCore;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Contacts")]
public sealed class ContactsController : EmailMarketingControllerBase
{
    public ContactsController(EmailMarketingApiClient api)
        : base(api)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new ContactIndexViewModel();

        try
        {
            model.Contacts = await Api.GetContactsAsync(HttpContext.RequestAborted);
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }

    [HttpGet("Edit/{id:guid?}")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Edit(Guid? id)
    {
        var model = new ContactEditViewModel { Id = id };

        if (id is null)
        {
            model.Form.Attributes.Add(new AttributeFormRow());
            return View(model);
        }

        try
        {
            var contact = await Api.GetContactAsync(id.Value, HttpContext.RequestAborted);
            model.Form = new ContactFormModel
            {
                Email = contact.Email,
                Name = contact.Name,
                ConsentStatus = contact.ConsentStatus,
                IsUnsubscribed = contact.IsUnsubscribed,
                IsBlacklisted = contact.IsBlacklisted,
                Attributes = contact.Attributes
                    .Select(pair => new AttributeFormRow { Key = pair.Key, Value = pair.Value })
                    .ToList()
            };

            if (model.Form.Attributes.Count == 0)
            {
                model.Form.Attributes.Add(new AttributeFormRow());
            }
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }

    [HttpPost("Edit/{id:guid?}")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Edit(Guid? id, ContactEditViewModel model)
    {
        model.Id = id;

        if (model.Form.Attributes.Count == 0)
        {
            model.Form.Attributes.Add(new AttributeFormRow());
        }

        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in model.Form.Attributes)
        {
            if (string.IsNullOrWhiteSpace(row.Key))
            {
                if (!string.IsNullOrWhiteSpace(row.Value))
                {
                    ModelState.AddModelError("Form.Attributes", "Для атрибута с значением нужен ключ.");
                }

                continue;
            }

            attributes[row.Key.Trim()] = row.Value;
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var cancellationToken = HttpContext.RequestAborted;

            if (id is null)
            {
                await Api.CreateContactAsync(
                    new CreateContactRequest(
                        model.Form.Email,
                        model.Form.Name,
                        attributes,
                        model.Form.ConsentStatus),
                    cancellationToken);
            }
            else
            {
                await Api.UpdateContactAsync(
                    id.Value,
                    new UpdateContactRequest(
                        model.Form.Email,
                        model.Form.Name,
                        attributes,
                        model.Form.IsUnsubscribed,
                        model.Form.IsBlacklisted,
                        model.Form.ConsentStatus),
                    cancellationToken);
            }

            return RedirectWithSuccess(nameof(Index), null, "Контакт сохранён.");
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeApiError(exception));
            return View(model);
        }
    }
}
