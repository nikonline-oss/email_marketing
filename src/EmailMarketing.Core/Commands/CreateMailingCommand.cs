namespace EmailMarketing.Core;

public sealed record CreateMailingCommand(
    Guid? CampaignId,
    Guid? TemplateId,
    string Name,
    string? Subject,
    string? HtmlBody,
    string? TextBody,
    string? FromEmail,
    string? FromName,
    IReadOnlyList<MailingSegmentCommand> Segments);
