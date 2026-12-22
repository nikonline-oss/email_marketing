
namespace EmailMarketing.Core;

public sealed record MailingSegmentRequest(Guid SegmentId, bool Include = true);

public sealed record CreateMailingRequest(
    Guid? CampaignId,
    Guid? TemplateId,
    string Name,
    string? Subject,
    string? HtmlBody,
    string? TextBody,
    string? FromEmail,
    string? FromName,
    List<MailingSegmentRequest>? Segments);

public sealed record UpdateMailingRequest(
    Guid CampaignId,
    string Name,
    string Subject,
    string HtmlBody,
    string? TextBody,
    string FromEmail,
    string? FromName,
    List<MailingSegmentRequest>? Segments);

public sealed record ScheduleMailingRequest(DateTimeOffset ScheduledAt);

public sealed record TestMailingRequest(
    string ToEmail,
    string? Name = null,
    Dictionary<string, string>? Attributes = null);

public sealed record MailingSegmentResponse(Guid SegmentId, bool Include);

public sealed record MailingResponse(
    Guid Id,
    Guid CampaignId,
    Guid? TemplateId,
    string Name,
    string Subject,
    string FromEmail,
    string? FromName,
    string HtmlBody,
    string? TextBody,
    MailingStatus Status,
    IReadOnlyList<MailingSegmentResponse> Segments,
    DateTimeOffset? ScheduledAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string? LastError,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static MailingResponse From(Mailing mailing) => new(
        mailing.Id,
        mailing.CampaignId,
        mailing.TemplateId,
        mailing.Name,
        mailing.Subject,
        mailing.FromEmail,
        mailing.FromName,
        mailing.HtmlBody,
        mailing.TextBody,
        mailing.Status,
        mailing.Segments
            .Select(item => new MailingSegmentResponse(item.SegmentId, item.Include))
            .ToList(),
        mailing.ScheduledAt,
        mailing.StartedAt,
        mailing.CompletedAt,
        mailing.LastError,
        mailing.CreatedAt,
        mailing.UpdatedAt);
}

public sealed record RecipientResponse(
    Guid Id,
    Guid MailingId,
    Guid ContactId,
    string Email,
    string? Name,
    string PublicToken,
    RecipientStatus Status,
    int Attempts,
    string? LastError,
    DateTimeOffset? NextAttemptAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? OpenedAt,
    DateTimeOffset? ClickedAt,
    int ClickCount,
    DateTimeOffset? UnsubscribedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static RecipientResponse From(MailingRecipient recipient) => new(
        recipient.Id,
        recipient.MailingId,
        recipient.ContactId,
        recipient.Email,
        recipient.Name,
        recipient.PublicToken,
        recipient.Status,
        recipient.Attempts,
        recipient.LastError,
        recipient.NextAttemptAt,
        recipient.SentAt,
        recipient.OpenedAt,
        recipient.ClickedAt,
        recipient.ClickCount,
        recipient.UnsubscribedAt,
        recipient.CreatedAt,
        recipient.UpdatedAt);
}
