using EmailMarketing.Core;

namespace EmailMarketing.AspNetCore;

public sealed record CreateContactRequest(
    string Email,
    string? Name = null,
    Dictionary<string, string>? Attributes = null,
    ConsentStatus ConsentStatus = ConsentStatus.Unknown);

public sealed record UpdateContactRequest(
    string Email,
    string? Name,
    Dictionary<string, string>? Attributes,
    bool IsUnsubscribed,
    bool IsBlacklisted,
    ConsentStatus ConsentStatus);

public sealed record ContactResponse(
    Guid Id,
    string Email,
    string? Name,
    IReadOnlyDictionary<string, string> Attributes,
    bool IsUnsubscribed,
    bool IsBlacklisted,
    ConsentStatus ConsentStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static ContactResponse From(Contact contact) => new(
        contact.Id,
        contact.Email,
        contact.Name,
        contact.Attributes,
        contact.IsUnsubscribed,
        contact.IsBlacklisted,
        contact.ConsentStatus,
        contact.CreatedAt,
        contact.UpdatedAt);
}
