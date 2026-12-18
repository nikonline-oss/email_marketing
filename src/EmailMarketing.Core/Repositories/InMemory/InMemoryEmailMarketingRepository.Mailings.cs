namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task<Mailing?> GetMailingAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _mailings.TryGetValue(id, out var mailing);
            return Task.FromResult(mailing);
        }
    }

    public Task<IReadOnlyList<Mailing>> ListMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Mailing> result = _mailings.Values
                .Where(item => campaignId is null || item.CampaignId == campaignId)
                .OrderByDescending(item => item.CreatedAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddMailingAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _mailings[mailing.Id] = mailing;
        }

        return Task.CompletedTask;
    }

    public Task UpdateMailingAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _mailings[mailing.Id] = mailing;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Mailing>> GetDueMailingsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Mailing> result = _mailings.Values
                .Where(item =>
                    item.Status == MailingStatus.Scheduled &&
                    item.ScheduledAt is not null &&
                    item.ScheduledAt <= now)
                .OrderBy(item => item.ScheduledAt)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<IReadOnlyList<Mailing>> GetSendingMailingsAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Mailing> result = _mailings.Values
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
        lock (_sync)
        {
            if (!_mailings.TryGetValue(mailingId, out var mailing))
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
        lock (_sync)
        {
            if (!_mailings.TryGetValue(mailingId, out var mailing) || mailing.Status != expectedStatus)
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
