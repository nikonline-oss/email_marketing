namespace EmailMarketing.Core;

/// <summary>
/// In-process repository. It is intended for tests, prototypes and the simple
/// integration path where persistence is supplied by the host application.
/// </summary>
public sealed partial class InMemoryEmailMarketingRepository : IEmailMarketingRepository
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, Campaign> _campaigns = new();
    private readonly Dictionary<Guid, Contact> _contacts = new();
    private readonly Dictionary<Guid, Segment> _segments = new();
    private readonly Dictionary<Guid, HashSet<Guid>> _segmentContacts = new();
    private readonly Dictionary<Guid, EmailTemplate> _templates = new();
    private readonly Dictionary<Guid, Mailing> _mailings = new();
    private readonly Dictionary<Guid, MailingRecipient> _recipients = new();
}
