using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemoryMailingRepository
    : InMemoryRepositoryBase<Mailing>, IMailingRepository
{
    public Task<Mailing?> GetMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Mailing>> ListMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Mailing> result = Items.Values
                .Where(item => campaignId is null || item.CampaignId == campaignId)
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddMailingAsync(Mailing mailing, CancellationToken cancellationToken = default) =>
        AddAsync(mailing, cancellationToken);

    public Task UpdateMailingAsync(Mailing mailing, CancellationToken cancellationToken = default) =>
        UpdateAsync(mailing, cancellationToken);

    public Task<IReadOnlyList<Mailing>> GetDueMailingsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Mailing> result = Items.Values
                .Where(item =>
                    item.Status == MailingStatus.Scheduled &&
                    item.ScheduledAt is not null &&
                    item.ScheduledAt <= now)
                .OrderBy(item => item.ScheduledAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Mailing>> GetSendingMailingsAsync(
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Mailing> result = Items.Values
                .Where(item => item.Status == MailingStatus.Sending)
                .OrderBy(item => item.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<bool> TryBeginPreparingAsync(
        Guid mailingId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (!Items.TryGetValue(mailingId, out var mailing))
            {
                return Task.FromResult(false);
            }

            if (mailing.Status is not (MailingStatus.Draft or MailingStatus.Scheduled))
            {
                return Task.FromResult(false);
            }

            mailing.Status = MailingStatus.Preparing;
            mailing.PreparingStartedAt = now;
            mailing.UpdatedAt = now;
            return Task.FromResult(true);
        }
    }

    public Task<bool> TrySetMailingStatusAsync(
        Guid mailingId,
        MailingStatus expectedStatus,
        MailingStatus newStatus,
        string? lastError,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (!Items.TryGetValue(mailingId, out var mailing) || mailing.Status != expectedStatus)
            {
                return Task.FromResult(false);
            }

            mailing.Status = newStatus;
            mailing.LastError = lastError;
            mailing.UpdatedAt = now;
            mailing.CompletedAt = newStatus is MailingStatus.Sent or MailingStatus.Failed or MailingStatus.Cancelled
                ? now
                : null;

            return Task.FromResult(true);
        }
    }
}
