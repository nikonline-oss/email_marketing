using System.Globalization;
using EmailMarketing.AspNetCore;
using EmailMarketing.Core;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Helpers;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.Security;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

[Route("Mailings")]
public sealed class MailingsController : EmailMarketingControllerBase
{
    public MailingsController(EmailMarketingApiClient api)
        : base(api)
    {
    }

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] Guid? campaignId)
    {
        var model = new MailingIndexViewModel { CampaignId = campaignId };
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            var campaignsTask = Api.GetCampaignsAsync(cancellationToken);
            var mailingsTask = Api.GetMailingsAsync(campaignId, cancellationToken);
            await Task.WhenAll(campaignsTask, mailingsTask);

            model.Campaigns = await campaignsTask;
            model.CampaignNames = model.Campaigns.ToDictionary(item => item.Id, item => item.Name);
            model.Mailings = await mailingsTask;
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }

    [HttpGet("Statuses")]
    public async Task<IActionResult> Statuses(
        [FromQuery] Guid? campaignId,
        CancellationToken cancellationToken)
    {
        try
        {
            var mailings = await Api.GetMailingsAsync(campaignId, cancellationToken);
            var items = mailings.Select(ToStatusItem).ToList();
            var activeCount = items.Count(item => IsActiveStatus(item.Status));
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            return Json(new MailingStatusListViewModel(items, items.Count, activeCount));
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            return StatusCode(503, new { error = DescribeApiError(exception) });
        }
    }

    [HttpGet("Live/{id:guid}")]
    public async Task<IActionResult> Live(Guid id)
    {
        try
        {
            var cancellationToken = HttpContext.RequestAborted;
            var mailingTask = Api.GetMailingAsync(id, cancellationToken);
            var statisticsTask = Api.GetMailingStatisticsAsync(id, cancellationToken);
            var recipientsTask = Api.GetMailingRecipientsAsync(id, cancellationToken);
            await Task.WhenAll(mailingTask, statisticsTask, recipientsTask);

            var mailing = await mailingTask;
            var statistics = await statisticsTask;
            var recipients = await recipientsTask;
            var result = new MailingLiveViewModel(
                mailing.Id,
                mailing.Status.ToString(),
                UiText.MailingStatusLabel(mailing.Status),
                UiText.MailingStatusClass(mailing.Status),
                UiText.FormatDate(mailing.ScheduledAt),
                UiText.FormatDate(mailing.StartedAt),
                UiText.FormatDate(mailing.CompletedAt),
                mailing.ScheduledAt is null
                    ? null
                    : mailing.ScheduledAt.Value.ToLocalTime().ToString(
                        "yyyy-MM-ddTHH:mm",
                        CultureInfo.InvariantCulture),
                mailing.LastError,
                statistics,
                recipients.Select(recipient => new MailingRecipientLiveViewModel(
                    recipient.Id,
                    recipient.Email,
                    recipient.Name,
                    recipient.Status.ToString(),
                    UiText.RecipientStatusLabel(recipient.Status),
                    UiText.RecipientStatusClass(recipient.Status),
                    recipient.Attempts,
                    UiText.FormatDate(recipient.SentAt),
                    UiText.FormatDate(recipient.OpenedAt),
                    recipient.ClickCount,
                    recipient.ClickedAt is null ? null : UiText.FormatDate(recipient.ClickedAt),
                    UiText.FormatDate(recipient.UnsubscribedAt),
                    recipient.LastError)).ToList());

            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            return Json(result);
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            return StatusCode(503, new { error = DescribeApiError(exception) });
        }
    }

    [HttpGet("Edit/{id:guid?}")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Edit(Guid? id)
    {
        var model = new MailingEditViewModel { Id = id };
        await LoadSupportAsync(model);

        if (id is null)
        {
            return View(model);
        }

        try
        {
            var mailing = await Api.GetMailingAsync(id.Value, HttpContext.RequestAborted);
            if (mailing.Status != MailingStatus.Draft)
            {
                return RedirectWithError(
                    nameof(Details),
                    new { id = mailing.Id },
                    "Редактировать можно только черновик. Откройте карточку рассылки, чтобы выполнить действия.");
            }

            model.Form = new MailingFormModel
            {
                Name = mailing.Name,
                CampaignId = mailing.CampaignId,
                TemplateId = mailing.TemplateId,
                Subject = mailing.Subject,
                FromEmail = mailing.FromEmail,
                FromName = mailing.FromName,
                HtmlBody = mailing.HtmlBody,
                TextBody = mailing.TextBody,
                IncludeSegmentIds = mailing.Segments
                    .Where(item => item.Include)
                    .Select(item => item.SegmentId)
                    .ToList(),
                ExcludeSegmentIds = mailing.Segments
                    .Where(item => !item.Include)
                    .Select(item => item.SegmentId)
                    .ToList()
            };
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
    public async Task<IActionResult> Edit(Guid? id, MailingEditViewModel model)
    {
        model.Id = id;

        if (!ValidateForm(model, id is not null))
        {
            await LoadSupportAsync(model);
            return View(model);
        }

        try
        {
            var cancellationToken = HttpContext.RequestAborted;
            var segments = BuildSegments(model.Form);

            if (id is null)
            {
                var mailing = await Api.CreateMailingAsync(
                    new CreateMailingRequest(
                        model.Form.CampaignId,
                        model.Form.TemplateId,
                        model.Form.Name,
                        NullIfWhiteSpace(model.Form.Subject),
                        NullIfWhiteSpace(model.Form.HtmlBody),
                        NullIfWhiteSpace(model.Form.TextBody),
                        NullIfWhiteSpace(model.Form.FromEmail),
                        NullIfWhiteSpace(model.Form.FromName),
                        segments),
                    cancellationToken);

                return RedirectWithSuccess(
                    nameof(Details),
                    new { id = mailing.Id },
                    "Черновик рассылки создан.");
            }

            var updated = await Api.UpdateMailingAsync(
                id.Value,
                new UpdateMailingRequest(
                    model.Form.CampaignId!.Value,
                    model.Form.Name,
                    model.Form.Subject!.Trim(),
                    model.Form.HtmlBody!,
                    NullIfWhiteSpace(model.Form.TextBody),
                    model.Form.FromEmail!.Trim(),
                    NullIfWhiteSpace(model.Form.FromName),
                    segments),
                cancellationToken);

            return RedirectWithSuccess(
                nameof(Details),
                new { id = updated.Id },
                "Черновик рассылки сохранён.");
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, DescribeApiError(exception));
            await LoadSupportAsync(model);
            return View(model);
        }
    }

    [HttpGet("Details/{id:guid}")]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = new MailingDetailsViewModel { Id = id };
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            var mailingTask = Api.GetMailingAsync(id, cancellationToken);
            var statisticsTask = Api.GetMailingStatisticsAsync(id, cancellationToken);
            var recipientsTask = Api.GetMailingRecipientsAsync(id, cancellationToken);
            var campaignsTask = Api.GetCampaignsAsync(cancellationToken);
            var segmentsTask = Api.GetSegmentsAsync(cancellationToken);

            await Task.WhenAll(mailingTask, statisticsTask, recipientsTask, campaignsTask, segmentsTask);

            model.Mailing = await mailingTask;
            model.Statistics = await statisticsTask;
            model.Recipients = await recipientsTask;
            var campaigns = await campaignsTask;
            var segments = await segmentsTask;

            model.CampaignName = campaigns.FirstOrDefault(item => item.Id == model.Mailing.CampaignId)?.Name;
            var segmentNames = segments.ToDictionary(item => item.Id, item => item.Name);
            model.IncludedSegments = model.Mailing.Segments
                .Where(item => item.Include)
                .Select(item => segmentNames.GetValueOrDefault(item.SegmentId, item.SegmentId.ToString()))
                .ToList();
            model.ExcludedSegments = model.Mailing.Segments
                .Where(item => !item.Include)
                .Select(item => segmentNames.GetValueOrDefault(item.SegmentId, item.SegmentId.ToString()))
                .ToList();
            model.ScheduledAtLocal = model.Mailing.ScheduledAt?.ToLocalTime().DateTime;
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }

    [HttpPost("Details/{id:guid}/schedule")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Schedule(Guid id, DateTime? scheduledAtLocal)
    {
        if (scheduledAtLocal is null)
        {
            return RedirectWithError(nameof(Details), new { id }, "Укажите дату и время запуска.");
        }

        var localDate = DateTime.SpecifyKind(scheduledAtLocal.Value, DateTimeKind.Local);
        var scheduledAt = new DateTimeOffset(localDate).ToUniversalTime();

        return await ExecuteActionAsync(
            id,
            cancellationToken => Api.ScheduleMailingAsync(
                id,
                new ScheduleMailingRequest(scheduledAt),
                cancellationToken),
            "Рассылка запланирована.");
    }

    [HttpPost("Details/{id:guid}/send-now")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public Task<IActionResult> SendNow(Guid id) =>
        ExecuteActionAsync(
            id,
            cancellationToken => Api.SendMailingNowAsync(id, cancellationToken),
            "Рассылка запущена. Фоновый воркер отправит письма.");

    [HttpPost("Details/{id:guid}/pause")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public Task<IActionResult> Pause(Guid id) =>
        ExecuteActionAsync(
            id,
            cancellationToken => Api.PauseMailingAsync(id, cancellationToken),
            "Рассылка поставлена на паузу.");

    [HttpPost("Details/{id:guid}/resume")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public Task<IActionResult> Resume(Guid id) =>
        ExecuteActionAsync(
            id,
            cancellationToken => Api.ResumeMailingAsync(id, cancellationToken),
            "Рассылка продолжена.");

    [HttpPost("Details/{id:guid}/cancel")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public Task<IActionResult> Cancel(Guid id) =>
        ExecuteActionAsync(
            id,
            cancellationToken => Api.CancelMailingAsync(id, cancellationToken),
            "Рассылка отменена.");

    [HttpPost("Details/{id:guid}/test")]
    [Authorize(Policy = AuthPolicies.CanEdit)]
    public async Task<IActionResult> Test(Guid id, string? testEmail, string? testName)
    {
        if (string.IsNullOrWhiteSpace(testEmail))
        {
            return RedirectWithError(nameof(Details), new { id }, "Укажите email для тестовой отправки.");
        }

        try
        {
            await Api.SendTestAsync(
                id,
                new TestMailingRequest(testEmail, testName),
                HttpContext.RequestAborted);
            TempData["Success"] = "Тестовое письмо отправлено. Проверьте Mailpit.";
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            TempData["Error"] = DescribeApiError(exception);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> ExecuteActionAsync(
        Guid id,
        Func<CancellationToken, Task> action,
        string successMessage)
    {
        try
        {
            await action(HttpContext.RequestAborted);
            TempData["Success"] = successMessage;
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            TempData["Error"] = DescribeApiError(exception);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private bool ValidateForm(MailingEditViewModel model, bool isEdit)
    {
        if (model.Form.IncludeSegmentIds.Count == 0)
        {
            ModelState.AddModelError(
                "Form.IncludeSegmentIds",
                "Выберите хотя бы один включающий сегмент.");
        }

        if (model.Form.IncludeSegmentIds.Intersect(model.Form.ExcludeSegmentIds).Any())
        {
            ModelState.AddModelError(
                "Form.IncludeSegmentIds",
                "Один и тот же сегмент нельзя одновременно включить и исключить.");
        }

        if (isEdit)
        {
            if (model.Form.CampaignId is null)
            {
                ModelState.AddModelError("Form.CampaignId", "Выберите кампанию.");
            }

            if (string.IsNullOrWhiteSpace(model.Form.Subject))
            {
                ModelState.AddModelError("Form.Subject", "Укажите тему письма.");
            }

            if (string.IsNullOrWhiteSpace(model.Form.HtmlBody))
            {
                ModelState.AddModelError("Form.HtmlBody", "Укажите HTML-содержимое.");
            }

            if (string.IsNullOrWhiteSpace(model.Form.FromEmail))
            {
                ModelState.AddModelError("Form.FromEmail", "Укажите отправителя.");
            }
        }
        else if (model.Form.TemplateId is null)
        {
            if (string.IsNullOrWhiteSpace(model.Form.Subject))
            {
                ModelState.AddModelError("Form.Subject", "Укажите тему или выберите шаблон.");
            }

            if (string.IsNullOrWhiteSpace(model.Form.HtmlBody))
            {
                ModelState.AddModelError("Form.HtmlBody", "Укажите HTML или выберите шаблон.");
            }
        }

        return ModelState.IsValid;
    }

    private static List<MailingSegmentRequest> BuildSegments(MailingFormModel form)
    {
        var result = form.IncludeSegmentIds
            .Distinct()
            .Select(id => new MailingSegmentRequest(id, true))
            .ToList();

        result.AddRange(form.ExcludeSegmentIds
            .Distinct()
            .Select(id => new MailingSegmentRequest(id, false)));

        return result;
    }

    private async Task LoadSupportAsync(MailingEditViewModel model)
    {
        try
        {
            var cancellationToken = HttpContext.RequestAborted;
            var campaignsTask = Api.GetCampaignsAsync(cancellationToken);
            var templatesTask = Api.GetTemplatesAsync(cancellationToken);
            var segmentsTask = Api.GetSegmentsAsync(cancellationToken);
            await Task.WhenAll(campaignsTask, templatesTask, segmentsTask);

            model.Campaigns = await campaignsTask;
            model.Templates = await templatesTask;
            model.Segments = await segmentsTask;
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }
    }

    private static MailingStatusItemViewModel ToStatusItem(MailingResponse mailing) => new(
        mailing.Id,
        mailing.Status.ToString(),
        UiText.MailingStatusLabel(mailing.Status),
        UiText.MailingStatusClass(mailing.Status),
        UiText.FormatDate(mailing.ScheduledAt),
        UiText.FormatDate(mailing.StartedAt),
        UiText.FormatDate(mailing.CompletedAt),
        mailing.LastError);

    private static bool IsActiveStatus(string status) =>
        status is nameof(MailingStatus.Scheduled)
            or nameof(MailingStatus.Preparing)
            or nameof(MailingStatus.Sending)
            or nameof(MailingStatus.Paused);

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
