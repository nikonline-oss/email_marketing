namespace EmailMarketing.EntityFrameworkCore;

public sealed class Mailing : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string? FromName { get; set; }
    public string HtmlBody { get; set; } = string.Empty;
    public string? TextBody { get; set; }
    public Guid? TemplateId { get; set; }
    public List<MailingSegment> Segments { get; set; } = [];
    public MailingStatus Status { get; set; } = MailingStatus.Draft;
    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset? PreparingStartedAt { get; set; }
    public DateTimeOffset? QueueBuiltAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
