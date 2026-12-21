namespace EmailMarketing.EntityFrameworkCore;

public sealed class MailingRecipient : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MailingId { get; set; }
    public Guid ContactId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string PublicToken { get; set; } = string.Empty;
    public RecipientStatus Status { get; set; } = RecipientStatus.Pending;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
    public DateTimeOffset? ClickedAt { get; set; }
    public int ClickCount { get; set; }
    public DateTimeOffset? UnsubscribedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
