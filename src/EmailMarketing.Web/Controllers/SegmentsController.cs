using EmailMarketing.AspNetCore;
using EmailMarketing.Core;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Segments")]
public sealed class SegmentsController : EmailMarketingControllerBase
{
    public SegmentsController(EmailMarketingApiClient api)
        : base(api)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var model = new SegmentIndexViewModel();

        try
        {
            model.Segments = await Api.GetSegmentsAsync(HttpContext.RequestAborted);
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
        var model = new SegmentEditViewModel { Id = id };

        try
        {
            var cancellationToken = HttpContext.RequestAborted;
            model.Contacts = await Api.GetContactsAsync(cancellationToken);

            if (id is null)
            {
                model.Form.Rules.Add(new SegmentRuleFormRow());
                return View(model);
            }

            var segment = await Api.GetSegmentAsync(id.Value, cancellationToken);
            model.Form = new SegmentFormModel
            {
                Name = segment.Name,
                Description = segment.Description,
                Kind = segment.Kind,
                Rules = segment.Rules
                    .Select(rule => new SegmentRuleFormRow
                    {
                        Field = rule.Field,
                        Operator = rule.Operator,
                        Value = rule.Value
                    })
                    .ToList()
            };

            if (segment.Kind == SegmentKind.Dynamic)
            {
                if (model.Form.Rules.Count == 0)
                {
                    model.Form.Rules.Add(new SegmentRuleFormRow());
                }
            }
            else
            {
                var members = await Api.GetSegmentMembersAsync(id.Value, cancellationToken);
                model.Form.SelectedContactIds = members.Select(item => item.Id).ToList();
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
    public async Task<IActionResult> Edit(Guid? id, SegmentEditViewModel model)
    {
        model.Id = id;
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            model.Contacts = await Api.GetContactsAsync(cancellationToken);
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeApiError(exception));
            return View(model);
        }

        if (id is not null)
        {
            try
            {
                model.Form.Kind = (await Api.GetSegmentAsync(id.Value, cancellationToken)).Kind;
            }
            catch (Exception exception) when (
                exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
            {
                ModelState.AddModelError(string.Empty, DescribeApiError(exception));
                return View(model);
            }
        }

        List<SegmentRule>? rules = null;
        if (model.Form.Kind == SegmentKind.Dynamic)
        {
            rules = [];
            foreach (var row in model.Form.Rules)
            {
                var field = row.Field?.Trim() ?? string.Empty;
                var value = row.Value?.Trim();

                if (field.Length == 0 && string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (field.Length == 0)
                {
                    ModelState.AddModelError("Form.Rules", "Укажите поле правила или удалите пустую строку.");
                    continue;
                }

                rules.Add(new SegmentRule
                {
                    Field = field,
                    Operator = row.Operator,
                    Value = value
                });
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var currentMemberIds = new HashSet<Guid>();
            if (id is not null && model.Form.Kind == SegmentKind.Static)
            {
                var currentMembers = await Api.GetSegmentMembersAsync(id.Value, cancellationToken);
                currentMemberIds = currentMembers.Select(item => item.Id).ToHashSet();
            }

            SegmentResponse savedSegment;
            if (id is null)
            {
                savedSegment = await Api.CreateSegmentAsync(
                    new CreateSegmentRequest(model.Form.Name, model.Form.Description, model.Form.Kind, rules),
                    cancellationToken);
            }
            else
            {
                savedSegment = await Api.UpdateSegmentAsync(
                    id.Value,
                    new UpdateSegmentRequest(model.Form.Name, model.Form.Description, rules),
                    cancellationToken);
            }

            if (model.Form.Kind == SegmentKind.Static)
            {
                var selected = model.Form.SelectedContactIds.ToHashSet();

                foreach (var contactId in selected.Except(currentMemberIds))
                {
                    await Api.AddContactToSegmentAsync(savedSegment.Id, contactId, cancellationToken);
                }

                foreach (var contactId in currentMemberIds.Except(selected))
                {
                    await Api.RemoveContactFromSegmentAsync(savedSegment.Id, contactId, cancellationToken);
                }
            }

            return RedirectWithSuccess(nameof(Index), null, "Сегмент сохранён.");
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeApiError(exception));
            return View(model);
        }
    }
}
