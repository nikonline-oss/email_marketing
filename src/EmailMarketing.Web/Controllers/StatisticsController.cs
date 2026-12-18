using EmailMarketing.AspNetCore;
using EmailMarketing.Core;
using EmailMarketing.Web.Clients;
using EmailMarketing.Web.Models;
using EmailMarketing.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmailMarketing.Web.Controllers;

public sealed class StatisticsController : EmailMarketingControllerBase
{
    public StatisticsController(EmailMarketingApiClient api)
        : base(api)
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
            var campaignsTask = Api.GetCampaignsAsync(cancellationToken);
            var mailingsTask = Api.GetMailingsAsync(campaignId, cancellationToken);
            await Task.WhenAll(campaignsTask, mailingsTask);

            model.Campaigns = await campaignsTask;
            var mailings = await mailingsTask;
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
            model.ErrorMessage = DescribeApiError(exception);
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

        using var semaphore = new SemaphoreSlim(8);
        var tasks = mailings.Select(async mailing =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                return await Api.GetMailingStatisticsAsync(mailing.Id, cancellationToken);
            }
            finally
            {
                semaphore.Release();
            }
        });

        return (await Task.WhenAll(tasks)).ToList();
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
