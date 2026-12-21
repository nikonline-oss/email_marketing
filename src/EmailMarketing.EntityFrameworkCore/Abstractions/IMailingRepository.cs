namespace EmailMarketing.EntityFrameworkCore;

public interface IMailingRepository
{
    Task<Mailing?> GetMailingAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> ListMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default);

    Task AddMailingAsync(Mailing mailing, CancellationToken cancellationToken = default);

    Task UpdateMailingAsync(Mailing mailing, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> GetDueMailingsAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> GetSendingMailingsAsync(CancellationToken cancellationToken = default);

    Task<bool> TryBeginPreparingAsync(
        Guid mailingId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<bool> TrySetMailingStatusAsync(
        Guid mailingId,
        MailingStatus expectedStatus,
        MailingStatus newStatus,
        string? lastError,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
