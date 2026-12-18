namespace EmailMarketing.Core;

public sealed class EmailTrackingService
{
    private readonly IEmailMarketingRepository _repository;
    private readonly TimeProvider _timeProvider;

    public EmailTrackingService(IEmailMarketingRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<bool> UnsubscribeAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var recipient = await _repository.GetRecipientByTokenAsync(token, cancellationToken);
        if (recipient is null)
        {
            return false;
        }

        var contact = await _repository.GetContactAsync(recipient.ContactId, cancellationToken);
        if (contact is null)
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow();
        if (!contact.IsUnsubscribed)
        {
            contact.IsUnsubscribed = true;
            contact.UpdatedAt = now;
            await _repository.UpdateContactAsync(contact, cancellationToken);
        }

        if (recipient.UnsubscribedAt is null)
        {
            recipient.UnsubscribedAt = now;
            recipient.UpdatedAt = now;
            await _repository.UpdateRecipientAsync(recipient, cancellationToken);
        }

        return true;
    }

    public async Task<bool> MarkOpenedAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var recipient = await _repository.GetRecipientByTokenAsync(token, cancellationToken);
        if (recipient is null)
        {
            return false;
        }

        if (recipient.OpenedAt is not null)
        {
            return true;
        }

        var now = _timeProvider.GetUtcNow();
        recipient.OpenedAt = now;
        recipient.UpdatedAt = now;
        await _repository.UpdateRecipientAsync(recipient, cancellationToken);
        return true;
    }

    public async Task<bool> MarkClickedAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var recipient = await _repository.GetRecipientByTokenAsync(token, cancellationToken);
        if (recipient is null)
        {
            return false;
        }

        var now = _timeProvider.GetUtcNow();
        recipient.ClickedAt ??= now;
        recipient.ClickCount++;
        recipient.UpdatedAt = now;
        await _repository.UpdateRecipientAsync(recipient, cancellationToken);
        return true;
    }
}
