using EmailMarketing.Core;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmailMarketing.Tests;

internal sealed class TestTimeProvider : TimeProvider
{
    private DateTimeOffset _now;

    public TestTimeProvider(DateTimeOffset now)
    {
        _now = now;
    }

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan delta) => _now = _now.Add(delta);
}

internal sealed class FakeEmailSender : IEmailSender
{
    private int _attempts;

    public List<EmailMessage> Messages { get; } = [];

    public Func<EmailMessage, int, Exception?>? FailWhen { get; set; }

    public Func<EmailMessage, int, Task>? BeforeSendAsync { get; set; }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        _attempts++;

        if (BeforeSendAsync is not null)
        {
            await BeforeSendAsync(message, _attempts);
        }

        var failure = FailWhen?.Invoke(message, _attempts);
        if (failure is not null)
        {
            throw failure;
        }

        Messages.Add(message);
    }
}

internal sealed class TestHarness
{
    public TestHarness(Action<EmailMarketingOptions>? configure = null)
    {
        Options = new EmailMarketingOptions
        {
            DefaultFromEmail = "noreply@example.test",
            DefaultFromName = "Example",
            PublicBaseUrl = "https://example.test",
            AllowedFromEmails = ["noreply@example.test"],
            RequireConsent = false,
            EnableBackgroundWorker = false,
            MaxSendAttempts = 3,
            RetryDelay = TimeSpan.FromMinutes(1)
        };

        configure?.Invoke(Options);

        Time = new TestTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        Repository = new InMemoryEmailMarketingRepository();
        Sender = new FakeEmailSender();
        var options = Microsoft.Extensions.Options.Options.Create(Options);
        var tokenGenerator = new EmailTokenGenerator();
        var renderer = new EmailTemplateRenderer(options);
        var validator = new MailingValidator(Repository, options);

        Dispatcher = new MailingDispatcher(
            Repository,
            options,
            Time,
            validator,
            renderer,
            tokenGenerator,
            Sender,
            NullLogger<MailingDispatcher>.Instance);

        Campaigns = new CampaignService(Repository, Time);
        Contacts = new ContactService(Repository, Time);
        Segments = new SegmentService(Repository, Time);
        Templates = new TemplateService(Repository, Time);
        Tracking = new EmailTrackingService(Repository, Time);
        MailingService = new MailingService(
            Repository,
            options,
            Time,
            Campaigns,
            validator,
            Dispatcher,
            renderer,
            Sender,
            tokenGenerator);
    }

    public EmailMarketingOptions Options { get; }

    public TestTimeProvider Time { get; }

    public InMemoryEmailMarketingRepository Repository { get; }

    public FakeEmailSender Sender { get; }

    public CampaignService Campaigns { get; }

    public ContactService Contacts { get; }

    public SegmentService Segments { get; }

    public TemplateService Templates { get; }

    public MailingService MailingService { get; }

    public MailingDispatcher Dispatcher { get; }

    public EmailTrackingService Tracking { get; }

    public async Task<(Campaign Campaign, Segment Segment, Contact Contact)> CreateBaseAsync(
        string email = "customer@example.test",
        string name = "Customer")
    {
        var campaign = await Campaigns.CreateAsync("Campaign");
        var contact = await Contacts.CreateAsync(email, name);
        var segment = await Segments.CreateAsync("Segment", null, SegmentKind.Static, null);
        await Segments.AddContactAsync(segment.Id, contact.Id);
        return (campaign, segment, contact);
    }

    public Task<Mailing> CreateMailingAsync(
        Campaign campaign,
        Segment segment,
        string? subject = "Hello {{Name}}",
        string? html = "<p>Hello {{Name}}!</p>",
        string? text = "Hello {{Name}}!")
    {
        return MailingService.CreateAsync(new CreateMailingCommand(
            campaign.Id,
            null,
            "Mailing",
            subject,
            html,
            text,
            null,
            null,
            [new MailingSegmentCommand(segment.Id, true)]));
    }
}
