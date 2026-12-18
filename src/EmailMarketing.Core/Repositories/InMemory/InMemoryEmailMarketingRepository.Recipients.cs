namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task AddRecipientsAsync(
        Guid mailingId,
        IReadOnlyCollection<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var existingEmails = new HashSet<string>(
                _recipients.Values
                    .Where(item => item.MailingId == mailingId)
                    .Select(item => item.Email),
                StringComparer.OrdinalIgnoreCase);

            var existingTokens = new HashSet<string>(
                _recipients.Values.Select(item => item.PublicToken),
                StringComparer.Ordinal);

            foreach (var recipient in recipients)
            {
                if (!existingEmails.Add(recipient.Email) || !existingTokens.Add(recipient.PublicToken))
                {
                    continue;
                }

                recipient.MailingId = mailingId;
                _recipients[recipient.Id] = recipient;
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MailingRecipient>> ListRecipientsAsync(
        Guid mailingId,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<MailingRecipient> result = _recipients.Values
                .Where(item => item.MailingId == mailingId)
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<MailingRecipient>> GetDueRecipientsAsync(
        Guid mailingId,
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<MailingRecipient> result = _recipients.Values
                .Where(item =>
                    item.MailingId == mailingId &&
                    item.Status == RecipientStatus.Pending &&
                    (item.NextAttemptAt is null || item.NextAttemptAt <= now))
                .OrderBy(item => item.CreatedAt)
                .ThenBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .Take(Math.Max(1, limit))
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<MailingRecipient?> GetRecipientByTokenAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var recipient = _recipients.Values.FirstOrDefault(item =>
                string.Equals(item.PublicToken, token, StringComparison.Ordinal));
            return Task.FromResult(recipient);
        }
    }

    public Task UpdateRecipientAsync(MailingRecipient recipient, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _recipients[recipient.Id] = recipient;
        }

        return Task.CompletedTask;
    }

    public Task UpdateRecipientsAsync(
        IEnumerable<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            foreach (var recipient in recipients)
            {
                _recipients[recipient.Id] = recipient;
            }
        }

        return Task.CompletedTask;
    }
}
