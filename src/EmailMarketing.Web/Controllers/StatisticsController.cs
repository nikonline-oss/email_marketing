using EmailMarketing.Core;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

public sealed class StatisticsController : EmailMarketingControllerBase
{
    public StatisticsController(EmailMarketingApiClient client)
        : base(client)
    {
    }

    [HttpGet("/Statistics")]
    [HttpGet("/Statistics/Index")]
    public async Task<IActionResult> Index([FromQuery] Guid? campaignId)
    {
        var model = new StatisticsViewModel { CampaignId = campaignId };
        var cancellationToken = HttpContext.RequestAborted;

        try
        {
            model.Campaigns = await Client.GetCampaignsAsync(cancellationToken);
            var mailings = await Client.GetMailingsAsync(campaignId, cancellationToken);
            var campaignMap = model.Campaigns.ToDictionary(item => item.Id);

            var statistics = await LoadStatisticsAsync(mailings, cancellationToken);
            model.Rows = mailings
                .Select((mailing, index) => new MailingStatRow(
                    mailing,
                    campaignMap.GetValueOrDefault(mailing.CampaignId),
                    statistics[index]))
                .OrderByDescending(item => item.Mailing.CreatedAt)
                .ToList();

            model.Totals = Sum(model.Rows.Select(item => item.Statistics));

            model.CampaignRows = model.Rows
                .GroupBy(item => item.Mailing.CampaignId)
                .Select(group =>
                {
                    var campaign = group.First().Campaign;
                    var groupedStatistics = Sum(group.Select(item => item.Statistics));
                    return new CampaignStatRow(campaign, group.Count(), groupedStatistics);
                })
                .OrderByDescending(item => item.Statistics.Sent)
                .ToList();
        }
        catch (Exception exception) when (
            exception is EmailMarketingApiException or HttpRequestException or TaskCanceledException)
        {
            model.ErrorMessage = DescribeError(exception);
        }

        return View(model);
    }

    private async Task<List<MailingStatistics>> LoadStatisticsAsync(
        IReadOnlyList<MailingResponse> mailings,
        CancellationToken cancellationToken)
    {
        if (mailings.Count == 0)
        {
            return [];
        }

        var result = new List<MailingStatistics>(mailings.Count);
        foreach (var mailing in mailings)
        {
            result.Add(await Client.GetMailingStatisticsAsync(mailing.Id, cancellationToken));
        }

        return result;
    }

    private static MailingStatistics Sum(IEnumerable<MailingStatistics> items)
    {
        var total = 0;
        var pending = 0;
        var sent = 0;
        var failed = 0;
        var skipped = 0;
        var opened = 0;
        var unsubscribed = 0;
        var clicked = 0;
        var clickCount = 0;

        foreach (var item in items)
        {
            total += item.Total;
            pending += item.Pending;
            sent += item.Sent;
            failed += item.Failed;
            skipped += item.Skipped;
            opened += item.Opened;
            unsubscribed += item.Unsubscribed;
            clicked += item.Clicked;
            clickCount += item.ClickCount;
        }

        return new MailingStatistics(
            total,
            pending,
            sent,
            failed,
            skipped,
            opened,
            unsubscribed,
            clicked,
            clickCount);
    }
}
