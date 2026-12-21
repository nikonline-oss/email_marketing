namespace EmailMarketing.EntityFrameworkCore;

public sealed class Contact : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public Dictionary<string, string> Attributes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsBlacklisted { get; set; }
    public bool IsUnsubscribed { get; set; }
    public ConsentStatus ConsentStatus { get; set; } = ConsentStatus.Unknown;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
