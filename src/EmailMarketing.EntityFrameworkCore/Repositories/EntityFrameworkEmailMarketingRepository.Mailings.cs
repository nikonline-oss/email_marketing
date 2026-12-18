using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public Task<Mailing?> GetMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Mailings.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Mailing>> ListMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Mailings.AsNoTracking().AsQueryable();
        if (campaignId is not null)
        {
            query = query.Where(item => item.CampaignId == campaignId);
        }

        return await query
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddMailingAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        _db.Mailings.Add(mailing);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateMailingAsync(Mailing mailing, CancellationToken cancellationToken = default)
    {
        _db.Mailings.Update(mailing);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Mailing>> GetDueMailingsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        return await _db.Mailings
            .AsNoTracking()
            .Where(item =>
                item.Status == MailingStatus.Scheduled &&
                item.ScheduledAt != null &&
                item.ScheduledAt <= now)
            .OrderBy(item => item.ScheduledAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Mailing>> GetSendingMailingsAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Mailings
            .AsNoTracking()
            .Where(item => item.Status == MailingStatus.Sending)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> TryBeginPreparingAsync(
        Guid mailingId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var affected = await _db.Mailings
            .Where(item =>
                item.Id == mailingId &&
                (item.Status == MailingStatus.Draft || item.Status == MailingStatus.Scheduled))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status, MailingStatus.Preparing)
                    .SetProperty(item => item.PreparingStartedAt, now)
                    .SetProperty(item => item.UpdatedAt, now),
                cancellationToken);

        _db.ChangeTracker.Clear();
        return affected > 0;
    }

    public async Task<bool> TrySetMailingStatusAsync(
        Guid mailingId,
        MailingStatus expectedStatus,
        MailingStatus newStatus,
        string? lastError,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset? completedAt = newStatus is MailingStatus.Sent or MailingStatus.Failed or MailingStatus.Cancelled
            ? now
            : null;

        var affected = await _db.Mailings
            .Where(item => item.Id == mailingId && item.Status == expectedStatus)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status, newStatus)
                    .SetProperty(item => item.LastError, lastError)
                    .SetProperty(item => item.CompletedAt, completedAt)
                    .SetProperty(item => item.UpdatedAt, now),
                cancellationToken);

        _db.ChangeTracker.Clear();
        return affected > 0;
    }
}
