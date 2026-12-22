using EmailMarketing.Core;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

public sealed class DashboardController : EmailMarketingControllerBase
{
    public DashboardController(EmailMarketingApiClient client)
        : base(client)
    {
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel();
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            var campaigns = await Client.GetCampaignsAsync(cancellationToken);
            var contacts = await Client.GetContactsAsync(cancellationToken);
            var segments = await Client.GetSegmentsAsync(cancellationToken);
            var templates = await Client.GetTemplatesAsync(cancellationToken);
            var mailings = await Client.GetMailingsAsync(cancellationToken: cancellationToken);

            model.CampaignsCount = campaigns.Count;
            model.ContactsCount = contacts.Count;
            model.SegmentsCount = segments.Count;
            model.TemplatesCount = templates.Count;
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
            model.ErrorMessage = DescribeError(exception);
        }

        return View(model);
    }
}
