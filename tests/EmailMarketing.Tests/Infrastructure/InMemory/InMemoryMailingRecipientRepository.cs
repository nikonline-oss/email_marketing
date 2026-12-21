using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemoryMailingRecipientRepository
    : InMemoryRepositoryBase<MailingRecipient>, IMailingRecipientRepository
{
    public Task AddRecipientsAsync(
        Guid mailingId,
        IReadOnlyCollection<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            var existingEmails = new HashSet<string>(
                Items.Values
                    .Where(item => item.MailingId == mailingId)
                    .Select(item => item.Email),
                StringComparer.OrdinalIgnoreCase);

            var existingTokens = new HashSet<string>(
                Items.Values.Select(item => item.PublicToken),
                StringComparer.Ordinal);

            foreach (var recipient in recipients)
            {
                if (!existingEmails.Add(recipient.Email) || !existingTokens.Add(recipient.PublicToken))
                {
                    continue;
                }

                recipient.MailingId = mailingId;
                Items[recipient.Id] = recipient;
            }
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<MailingRecipient>> ListRecipientsAsync(
        Guid mailingId,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<MailingRecipient> result = Items.Values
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
        lock (Sync)
        {
            IReadOnlyList<MailingRecipient> result = Items.Values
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
        lock (Sync)
        {
            var recipient = Items.Values.FirstOrDefault(item =>
                string.Equals(item.PublicToken, token, StringComparison.Ordinal));
            return Task.FromResult(recipient);
        }
    }

    public Task UpdateRecipientAsync(
        MailingRecipient recipient,
        CancellationToken cancellationToken = default) =>
        UpdateAsync(recipient, cancellationToken);

    public Task UpdateRecipientsAsync(
        IEnumerable<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            foreach (var recipient in recipients)
            {
                Items[recipient.Id] = recipient;
            }
        }

        return Task.CompletedTask;
    }
}
