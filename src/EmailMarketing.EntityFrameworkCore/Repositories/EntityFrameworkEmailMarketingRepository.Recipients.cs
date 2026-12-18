using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public async Task AddRecipientsAsync(
        Guid mailingId,
        IReadOnlyCollection<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        var emails = recipients.Select(item => item.Email).ToArray();
        var tokens = recipients.Select(item => item.PublicToken).ToArray();

        var existingEmails = await _db.MailingRecipients
            .Where(item => item.MailingId == mailingId && emails.Contains(item.Email))
            .Select(item => item.Email)
            .ToListAsync(cancellationToken);

        var existingTokens = await _db.MailingRecipients
            .Where(item => tokens.Contains(item.PublicToken))
            .Select(item => item.PublicToken)
            .ToListAsync(cancellationToken);

        var emailSet = new HashSet<string>(existingEmails, StringComparer.OrdinalIgnoreCase);
        var tokenSet = new HashSet<string>(existingTokens, StringComparer.Ordinal);

        foreach (var recipient in recipients)
        {
            recipient.MailingId = mailingId;
            if (!emailSet.Add(recipient.Email) || !tokenSet.Add(recipient.PublicToken))
            {
                continue;
            }

            _db.MailingRecipients.Add(recipient);
        }

        await SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MailingRecipient>> ListRecipientsAsync(
        Guid mailingId,
        CancellationToken cancellationToken = default)
    {
        return await _db.MailingRecipients
            .AsNoTracking()
            .Where(item => item.MailingId == mailingId)
            .OrderBy(item => item.Email)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MailingRecipient>> GetDueRecipientsAsync(
        Guid mailingId,
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken = default)
    {
        return await _db.MailingRecipients
            .AsNoTracking()
            .Where(item =>
                item.MailingId == mailingId &&
                item.Status == RecipientStatus.Pending &&
                (item.NextAttemptAt == null || item.NextAttemptAt <= now))
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Email)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);
    }

    public Task<MailingRecipient?> GetRecipientByTokenAsync(
        string token,
        CancellationToken cancellationToken = default) =>
        _db.MailingRecipients.AsNoTracking().FirstOrDefaultAsync(item => item.PublicToken == token, cancellationToken);

    public async Task UpdateRecipientAsync(
        MailingRecipient recipient,
        CancellationToken cancellationToken = default)
    {
        _db.MailingRecipients.Update(recipient);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateRecipientsAsync(
        IEnumerable<MailingRecipient> recipients,
        CancellationToken cancellationToken = default)
    {
        _db.MailingRecipients.UpdateRange(recipients);
        await SaveChangesAsync(cancellationToken);
    }
}
