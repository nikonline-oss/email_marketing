using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

public sealed record MailingSendPlan(
    Mailing Mailing,
    Campaign Campaign,
    IReadOnlyList<Segment> Segments);

public sealed class MailingValidator
{
    private readonly ICampaignRepository _campaigns;
    private readonly ISegmentRepository _segments;
    private readonly IOptions<EmailMarketingOptions> _options;

    public MailingValidator(ICampaignRepository campaigns, ISegmentRepository segments, IOptions<EmailMarketingOptions> options)
    {
        _campaigns = campaigns;
        _segments = segments;
        _options = options;
    }

    public void ValidateContent(Mailing mailing)
    {
        var fromEmail = EmailAddressHelper.Normalize(mailing.FromEmail);
        EmailAddressHelper.EnsureAllowedSender(fromEmail, _options.Value);
        _ = TextRules.RequireSubject(mailing.Subject);
        _ = TextRules.RequireHtml(mailing.HtmlBody);
    }

    public async Task<MailingSendPlan> ValidateDraftAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        ValidateContent(mailing);

        if (mailing.Segments.Count(item => item.Include) == 0)
        {
            throw EmailMarketingException.Validation("A mailing must contain at least one included segment.");
        }

        var campaign = await _campaigns.GetCampaignAsync(mailing.CampaignId, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Campaign '{mailing.CampaignId}' was not found.");

        var segments = new List<Segment>();
        var requestedIds = mailing.Segments
            .Select(item => item.SegmentId)
            .Distinct()
            .ToArray();

        foreach (var segmentId in requestedIds)
        {
            var segment = await _segments.GetSegmentAsync(segmentId, cancellationToken)
                ?? throw EmailMarketingException.NotFound($"Segment '{segmentId}' was not found.");
            segments.Add(segment);
        }

        return new MailingSendPlan(mailing, campaign, segments);
    }

    public async Task<MailingSendPlan> ValidateForSendAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        var plan = await ValidateDraftAsync(mailing, cancellationToken);

        if (!plan.Campaign.IsActive)
        {
            throw EmailMarketingException.Conflict(
                $"Campaign '{plan.Campaign.Name}' is inactive. Activate it before sending the mailing.");
        }

        return plan;
    }
}
