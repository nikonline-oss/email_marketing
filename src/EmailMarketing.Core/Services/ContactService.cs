namespace EmailMarketing.Core;

public sealed class ContactService
{
    private readonly IEmailMarketingRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ContactService(IEmailMarketingRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<Contact> CreateAsync(
        string email,
        string? name = null,
        IReadOnlyDictionary<string, string>? attributes = null,
        ConsentStatus consentStatus = ConsentStatus.Unknown,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = EmailAddressHelper.Normalize(email);

        if (await _repository.GetContactByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            throw EmailMarketingException.Conflict($"Contact '{normalizedEmail}' already exists.");
        }

        var now = _timeProvider.GetUtcNow();
        var contact = new Contact
        {
            Email = normalizedEmail,
            Name = TextRules.Optional(name),
            Attributes = CopyAttributes(attributes),
            ConsentStatus = consentStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddContactAsync(contact, cancellationToken);
        return contact;
    }

    public Task<IReadOnlyList<Contact>> ListAsync(CancellationToken cancellationToken = default) =>
        _repository.ListContactsAsync(cancellationToken);

    public async Task<Contact> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _repository.GetContactAsync(id, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Contact '{id}' was not found.");
    }

    public async Task<Contact> UpdateAsync(
        Guid id,
        string email,
        string? name,
        IReadOnlyDictionary<string, string>? attributes,
        bool isUnsubscribed,
        bool isBlacklisted,
        ConsentStatus consentStatus,
        CancellationToken cancellationToken = default)
    {
        var contact = await GetAsync(id, cancellationToken);
        var normalizedEmail = EmailAddressHelper.Normalize(email);
        var duplicate = await _repository.GetContactByEmailAsync(normalizedEmail, cancellationToken);

        if (duplicate is not null && duplicate.Id != id)
        {
            throw EmailMarketingException.Conflict($"Contact '{normalizedEmail}' already exists.");
        }

        contact.Email = normalizedEmail;
        contact.Name = TextRules.Optional(name);
        contact.Attributes = CopyAttributes(attributes);
        contact.IsUnsubscribed = isUnsubscribed;
        contact.IsBlacklisted = isBlacklisted;
        contact.ConsentStatus = consentStatus;
        contact.UpdatedAt = _timeProvider.GetUtcNow();

        await _repository.UpdateContactAsync(contact, cancellationToken);
        return contact;
    }

    private static Dictionary<string, string> CopyAttributes(IReadOnlyDictionary<string, string>? attributes)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (attributes is null)
        {
            return result;
        }

        foreach (var pair in attributes)
        {
            result[pair.Key] = pair.Value;
        }

        return result;
    }
}
