namespace EmailMarketing.Core;

public interface IEmailMarketingRepository
{
    Task<Campaign?> GetCampaignAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Campaign>> ListCampaignsAsync(CancellationToken cancellationToken = default);

    Task AddCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default);

    Task UpdateCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default);

    Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Contact?> GetContactByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ListContactsAsync(CancellationToken cancellationToken = default);

    Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default);

    Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default);

    Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Segment>> ListSegmentsAsync(CancellationToken cancellationToken = default);

    Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default);

    Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(Segment segment, CancellationToken cancellationToken = default);

    Task AddContactToStaticSegmentAsync(Guid segmentId, Guid contactId, CancellationToken cancellationToken = default);

    Task RemoveContactFromStaticSegmentAsync(Guid segmentId, Guid contactId, CancellationToken cancellationToken = default);

    Task<EmailTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken cancellationToken = default);

    Task AddTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);

    Task UpdateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default);

    Task<Mailing?> GetMailingAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> ListMailingsAsync(Guid? campaignId = null, CancellationToken cancellationToken = default);

    Task AddMailingAsync(Mailing mailing, CancellationToken cancellationToken = default);

    Task UpdateMailingAsync(Mailing mailing, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> GetDueMailingsAsync(DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Mailing>> GetSendingMailingsAsync(CancellationToken cancellationToken = default);

    Task<bool> TryBeginPreparingAsync(Guid mailingId, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<bool> TrySetMailingStatusAsync(
        Guid mailingId,
        MailingStatus expectedStatus,
        MailingStatus newStatus,
        string? lastError,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task AddRecipientsAsync(Guid mailingId, IReadOnlyCollection<MailingRecipient> recipients, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MailingRecipient>> ListRecipientsAsync(Guid mailingId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MailingRecipient>> GetDueRecipientsAsync(Guid mailingId, DateTimeOffset now, int limit, CancellationToken cancellationToken = default);

    Task<MailingRecipient?> GetRecipientByTokenAsync(string token, CancellationToken cancellationToken = default);

    Task UpdateRecipientAsync(MailingRecipient recipient, CancellationToken cancellationToken = default);

    Task UpdateRecipientsAsync(IEnumerable<MailingRecipient> recipients, CancellationToken cancellationToken = default);
}
