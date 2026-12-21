namespace EmailMarketing.EntityFrameworkCore;

public interface IMailingRecipientRepository
{
    Task AddRecipientsAsync(
        Guid mailingId,
        IReadOnlyCollection<MailingRecipient> recipients,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MailingRecipient>> ListRecipientsAsync(
        Guid mailingId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MailingRecipient>> GetDueRecipientsAsync(
        Guid mailingId,
        DateTimeOffset now,
        int limit,
        CancellationToken cancellationToken = default);

    Task<MailingRecipient?> GetRecipientByTokenAsync(
        string token,
        CancellationToken cancellationToken = default);

    Task UpdateRecipientAsync(MailingRecipient recipient, CancellationToken cancellationToken = default);

    Task UpdateRecipientsAsync(
        IEnumerable<MailingRecipient> recipients,
        CancellationToken cancellationToken = default);
}
