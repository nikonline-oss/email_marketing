using EmailMarketing.Core;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

public sealed class DashboardController : EmailMarketingControllerBase
{
    public DashboardController(EmailMarketingApiClient api)
        : base(api)
    {
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel();
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            var campaignsTask = Api.GetCampaignsAsync(cancellationToken);
            var contactsTask = Api.GetContactsAsync(cancellationToken);
            var segmentsTask = Api.GetSegmentsAsync(cancellationToken);
            var templatesTask = Api.GetTemplatesAsync(cancellationToken);
            var mailingsTask = Api.GetMailingsAsync(cancellationToken: cancellationToken);

            await Task.WhenAll(campaignsTask, contactsTask, segmentsTask, templatesTask, mailingsTask);

            var campaigns = await campaignsTask;
            var mailings = await mailingsTask;

            model.CampaignsCount = campaigns.Count;
            model.ContactsCount = (await contactsTask).Count;
            model.SegmentsCount = (await segmentsTask).Count;
            model.TemplatesCount = (await templatesTask).Count;
            model.MailingsCount = mailings.Count;
            model.ActiveMailingsCount = mailings.Count(item =>
                item.Status is MailingStatus.Scheduled or MailingStatus.Preparing or MailingStatus.Sending or MailingStatus.Paused);
            model.CampaignNames = campaigns.ToDictionary(item => item.Id, item => item.Name);
            model.RecentMailings = mailings
                .OrderByDescending(item => item.CreatedAt)
                .Take(6)
                .ToList();
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeApiError(exception);
        }

        return View(model);
    }
}
