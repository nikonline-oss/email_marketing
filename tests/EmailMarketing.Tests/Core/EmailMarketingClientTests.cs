using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class EmailMarketingClientTests
{
    [Fact]
    public async Task Client_creates_and_reads_entities_through_the_in_process_facade()
    {
        var harness = new TestHarness();

        var campaign = await harness.Client.CreateCampaignAsync(
            new CreateCampaignRequest("Client campaign"));
        var contact = await harness.Client.CreateContactAsync(
            new CreateContactRequest("client@example.test", "Client contact"));
        var segment = await harness.Client.CreateSegmentAsync(
            new CreateSegmentRequest("Client segment", null, SegmentKind.Static));
        await harness.Client.AddContactToSegmentAsync(segment.Id, contact.Id);
        var mailing = await harness.Client.CreateMailingAsync(
            new CreateMailingRequest(
                campaign.Id,
                TemplateId: null,
                Name: "Client mailing",
                Subject: "Client subject",
                HtmlBody: "<p>Client body</p>",
                TextBody: "Client body",
                FromEmail: null,
                FromName: null,
                Segments: [new MailingSegmentRequest(segment.Id, true)]));

        Assert.Equal("Client campaign", (await harness.Client.GetCampaignAsync(campaign.Id)).Name);
        Assert.Single(await harness.Client.GetContactsAsync());
        Assert.Single(await harness.Client.GetSegmentMembersAsync(segment.Id));
        Assert.Equal("Client mailing", (await harness.Client.GetMailingAsync(mailing.Id)).Name);
        Assert.Equal(0, (await harness.Client.GetMailingStatisticsAsync(mailing.Id)).Total);

        var settings = await harness.Client.GetSettingsAsync();
        Assert.Equal("noreply@example.test", settings.DefaultFromEmail);
    }

    [Fact]
    public async Task Client_updates_settings_through_the_in_process_facade()
    {
        var harness = new TestHarness();

        var updated = await harness.Client.UpdateSettingsAsync(
            new UpdateEmailMarketingSettingsRequest(
                DefaultFromEmail: "news@example.test",
                DefaultFromName: "News",
                AllowedFromEmails: ["news@example.test"],
                PublicBaseUrl: "https://example.test",
                OpenTrackingEnabled: true,
                ClickTrackingEnabled: true,
                RequireConsent: true,
                EnableBackgroundWorker: false,
                PollingInterval: TimeSpan.FromSeconds(5),
                RecipientsBatchSize: 25,
                MaxSendAttempts: 2,
                RetryDelay: TimeSpan.FromMinutes(2),
                UnsubscribeFooterHtml: "<p>Unsubscribe</p>",
                UnsubscribeFooterText: "Unsubscribe",
                Smtp: new UpdateSmtpSettingsRequest(
                    Host: "smtp.example.test",
                    Port: 2525,
                    UseStartTls: true,
                    UseSsl: false,
                    UserName: "user",
                    Password: null,
                    TrustedCertificateThumbprint: null,
                    TimeoutSeconds: 30,
                    ReplyToEmail: "reply@example.test",
                    ReplyToName: "Reply")));

        Assert.Equal("news@example.test", updated.DefaultFromEmail);
        Assert.True(updated.RequireConsent);
        Assert.Equal("smtp.example.test", updated.Smtp.Host);
        Assert.Equal(25, updated.RecipientsBatchSize);
        Assert.False(updated.Smtp.PasswordConfigured);
    }
}
