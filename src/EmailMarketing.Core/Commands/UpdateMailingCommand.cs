namespace EmailMarketing.Core;

public sealed record UpdateMailingCommand(
    Guid CampaignId,
    string Name,
    string Subject,
    string HtmlBody,
    string? TextBody,
    string FromEmail,
    string? FromName,
    IReadOnlyList<MailingSegmentCommand> Segments);
