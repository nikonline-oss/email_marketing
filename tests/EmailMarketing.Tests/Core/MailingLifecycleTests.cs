using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class MailingLifecycleTests
{
    [Fact]
    public async Task SendNow_QueuesAndDeliversPersonalizedMessages()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);

        var started = await harness.MailingService.SendNowAsync(mailing.Id);
        Assert.Equal(MailingStatus.Sending, started.Status);

        var sent = await harness.Dispatcher.ProcessDueAsync();
        Assert.Equal(1, sent);

        var finished = await harness.MailingService.GetAsync(mailing.Id);
        Assert.Equal(MailingStatus.Sent, finished.Status);

        var message = Assert.Single(harness.Sender.Messages);
        Assert.Equal("Hello Customer", message.Subject);
        Assert.Contains("Hello Customer!", message.HtmlBody);
        Assert.Contains("/email-marketing/open?token=", message.HtmlBody);
        Assert.NotNull(message.UnsubscribeUrl);

        var statistics = await harness.MailingService.GetStatisticsAsync(mailing.Id);
        Assert.Equal(1, statistics.Total);
        Assert.Equal(1, statistics.Sent);
        Assert.Equal(0, statistics.Pending);
    }

    [Fact]
    public async Task Queue_AppliesExclusionsBlacklistConsentAndDeduplication()
    {
        var harness = new TestHarness(options => options.RequireConsent = true);
        var campaign = await harness.Campaigns.CreateAsync("Campaign");

        var valid = await harness.Contacts.CreateAsync(
            "valid@example.test",
            "Valid",
            null,
            ConsentStatus.Confirmed);

        var blacklisted = await harness.Contacts.CreateAsync(
            "blacklisted@example.test",
            null,
            null,
            ConsentStatus.Confirmed);
        await harness.Contacts.UpdateAsync(
            blacklisted.Id,
            blacklisted.Email,
            blacklisted.Name,
            blacklisted.Attributes,
            false,
            true,
            ConsentStatus.Confirmed);

        var unsubscribed = await harness.Contacts.CreateAsync(
            "unsubscribed@example.test",
            null,
            null,
            ConsentStatus.Confirmed);
        await harness.Contacts.UpdateAsync(
            unsubscribed.Id,
            unsubscribed.Email,
            unsubscribed.Name,
            unsubscribed.Attributes,
            true,
            false,
            ConsentStatus.Confirmed);

        var noConsent = await harness.Contacts.CreateAsync(
            "unknown@example.test",
            null,
            null,
            ConsentStatus.Unknown);

        var excluded = await harness.Contacts.CreateAsync(
            "excluded@example.test",
            null,
            null,
            ConsentStatus.Confirmed);

        var includeOne = await harness.Segments.CreateAsync("Include one", null, SegmentKind.Static, null);
        var includeTwo = await harness.Segments.CreateAsync("Include two", null, SegmentKind.Static, null);
        var exclude = await harness.Segments.CreateAsync("Exclude", null, SegmentKind.Static, null);

        foreach (var contact in new[] { valid, blacklisted, unsubscribed, noConsent, excluded })
        {
            await harness.Segments.AddContactAsync(includeOne.Id, contact.Id);
        }

        await harness.Segments.AddContactAsync(includeTwo.Id, valid.Id);
        await harness.Segments.AddContactAsync(exclude.Id, excluded.Id);

        var mailing = await harness.MailingService.CreateAsync(new CreateMailingCommand(
            campaign.Id,
            null,
            "Exclusions",
            "Subject",
            "<p>Body</p>",
            null,
            null,
            null,
            [
                new MailingSegmentCommand(includeOne.Id, true),
                new MailingSegmentCommand(includeTwo.Id, true),
                new MailingSegmentCommand(exclude.Id, false)
            ]));

        await harness.MailingService.SendNowAsync(mailing.Id);
        var queued = await harness.MailingService.GetRecipientsAsync(mailing.Id);
        var recipient = Assert.Single(queued);
        Assert.Equal("valid@example.test", recipient.Email);

        await harness.Dispatcher.ProcessDueAsync();
        Assert.Single(harness.Sender.Messages);
    }

    [Fact]
    public async Task Schedule_SendsOnlyWhenDue()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);

        var scheduledAt = harness.Time.GetUtcNow().AddMinutes(10);
        var scheduled = await harness.MailingService.ScheduleAsync(mailing.Id, scheduledAt);
        Assert.Equal(MailingStatus.Scheduled, scheduled.Status);

        Assert.Equal(0, await harness.Dispatcher.ProcessDueAsync());
        Assert.Empty(harness.Sender.Messages);

        harness.Time.Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(1, await harness.Dispatcher.ProcessDueAsync());
        Assert.Single(harness.Sender.Messages);
        Assert.Equal(MailingStatus.Sent, (await harness.MailingService.GetAsync(mailing.Id)).Status);
    }

    [Fact]
    public async Task Schedule_NormalizesNonUtcOffsetToUtc()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);

        var localScheduledAt = harness.Time.GetUtcNow()
            .AddMinutes(10)
            .ToOffset(TimeSpan.FromHours(3));
        var scheduled = await harness.MailingService.ScheduleAsync(mailing.Id, localScheduledAt);

        Assert.Equal(TimeSpan.Zero, scheduled.ScheduledAt!.Value.Offset);
        Assert.Equal(localScheduledAt.ToUniversalTime(), scheduled.ScheduledAt.Value);
    }

    [Fact]
    public async Task Retry_ReprocessesTransientFailure()
    {
        var harness = new TestHarness(options =>
        {
            options.MaxSendAttempts = 2;
            options.RetryDelay = TimeSpan.FromMinutes(1);
        });

        harness.Sender.FailWhen = (_, attempt) =>
            attempt == 1 ? new EmailDeliveryException("Temporary SMTP failure.") : null;

        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);
        await harness.MailingService.SendNowAsync(mailing.Id);

        Assert.Equal(0, await harness.Dispatcher.ProcessDueAsync());

        var failedAttempt = Assert.Single(await harness.MailingService.GetRecipientsAsync(mailing.Id));
        Assert.Equal(RecipientStatus.Pending, failedAttempt.Status);
        Assert.Equal(1, failedAttempt.Attempts);
        Assert.Equal(MailingStatus.Sending, (await harness.MailingService.GetAsync(mailing.Id)).Status);

        harness.Time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(1, await harness.Dispatcher.ProcessDueAsync());
        var finished = await harness.MailingService.GetAsync(mailing.Id);
        Assert.Equal(MailingStatus.Sent, finished.Status);
        Assert.Single(harness.Sender.Messages);
    }

    [Fact]
    public async Task PauseAndResume_ControlsDelivery()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);
        await harness.MailingService.SendNowAsync(mailing.Id);

        var paused = await harness.MailingService.PauseAsync(mailing.Id);
        Assert.Equal(MailingStatus.Paused, paused.Status);
        Assert.Equal(0, await harness.Dispatcher.ProcessDueAsync());
        Assert.Empty(harness.Sender.Messages);

        var resumed = await harness.MailingService.ResumeAsync(mailing.Id);
        Assert.Equal(MailingStatus.Sending, resumed.Status);
        Assert.Equal(1, await harness.Dispatcher.ProcessDueAsync());
        Assert.Single(harness.Sender.Messages);
    }

    [Fact]
    public async Task Cancel_SkipsPendingRecipients()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);
        await harness.MailingService.SendNowAsync(mailing.Id);

        var cancelled = await harness.MailingService.CancelAsync(mailing.Id);
        Assert.Equal(MailingStatus.Cancelled, cancelled.Status);

        Assert.Equal(0, await harness.Dispatcher.ProcessDueAsync());
        Assert.Empty(harness.Sender.Messages);

        var statistics = await harness.MailingService.GetStatisticsAsync(mailing.Id);
        Assert.Equal(1, statistics.Skipped);
        Assert.Equal(0, statistics.Pending);
    }

    [Fact]
    public async Task InactiveCampaign_BlocksExplicitSendWithoutDestroyingDraft()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);

        await harness.Campaigns.UpdateAsync(campaign.Id, campaign.Name, campaign.Description, false);

        var exception = await Assert.ThrowsAsync<EmailMarketingException>(() =>
            harness.MailingService.SendNowAsync(mailing.Id));

        Assert.Equal(EmailMarketingErrorKind.Conflict, exception.Kind);
        var stillDraft = await harness.MailingService.GetAsync(mailing.Id);
        Assert.Equal(MailingStatus.Draft, stillDraft.Status);
    }

    [Fact]
    public async Task CancelDuringDelivery_LeavesNoPendingRecipients()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);
        await harness.MailingService.SendNowAsync(mailing.Id);

        harness.Sender.BeforeSendAsync = async (_, _) =>
        {
            await harness.MailingService.CancelAsync(mailing.Id);
            throw new EmailDeliveryException("SMTP failed while the mailing was being cancelled.");
        };

        Assert.Equal(0, await harness.Dispatcher.ProcessDueAsync());

        var statistics = await harness.MailingService.GetStatisticsAsync(mailing.Id);
        Assert.Equal(0, statistics.Pending);
        Assert.Equal(1, statistics.Skipped);
        Assert.Equal(MailingStatus.Cancelled, (await harness.MailingService.GetAsync(mailing.Id)).Status);
    }

    [Fact]
    public async Task OpenAndUnsubscribeTracking_UpdateStatistics()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);
        await harness.MailingService.SendNowAsync(mailing.Id);
        await harness.Dispatcher.ProcessDueAsync();

        var recipient = Assert.Single(await harness.MailingService.GetRecipientsAsync(mailing.Id));
        Assert.True(await harness.Tracking.MarkOpenedAsync(recipient.PublicToken));
        Assert.True(await harness.Tracking.MarkClickedAsync(recipient.PublicToken));
        Assert.True(await harness.Tracking.MarkClickedAsync(recipient.PublicToken));
        Assert.True(await harness.Tracking.UnsubscribeAsync(recipient.PublicToken));

        var contact = await harness.Contacts.GetAsync(recipient.ContactId);
        Assert.True(contact.IsUnsubscribed);

        var trackedRecipient = Assert.Single(await harness.MailingService.GetRecipientsAsync(mailing.Id));
        Assert.NotNull(trackedRecipient.ClickedAt);
        Assert.Equal(2, trackedRecipient.ClickCount);

        var statistics = await harness.MailingService.GetStatisticsAsync(mailing.Id);
        Assert.Equal(1, statistics.Opened);
        Assert.Equal(1, statistics.Clicked);
        Assert.Equal(2, statistics.ClickCount);
        Assert.Equal(1, statistics.Unsubscribed);
    }

    [Fact]
    public async Task SendTest_SendsWithoutCreatingQueue()
    {
        var harness = new TestHarness();
        var (campaign, segment, _) = await harness.CreateBaseAsync();
        var mailing = await harness.CreateMailingAsync(campaign, segment);

        await harness.MailingService.SendTestAsync(
            mailing.Id,
            new TestSendCommand("test@example.test", "Test", new Dictionary<string, string> { ["city"] = "Казань" }));

        var message = Assert.Single(harness.Sender.Messages);
        Assert.Equal("Hello Test", message.Subject);
        Assert.DoesNotContain("/email-marketing/open?token=", message.HtmlBody);
        Assert.NotNull(message.UnsubscribeUrl);

        var statistics = await harness.MailingService.GetStatisticsAsync(mailing.Id);
        Assert.Equal(0, statistics.Total);
        Assert.Equal(MailingStatus.Draft, (await harness.MailingService.GetAsync(mailing.Id)).Status);
    }

    [Fact]
    public async Task Template_IsCopiedIntoDraftAndDefaultCampaignIsCreated()
    {
        var harness = new TestHarness();
        var segment = await harness.Segments.CreateAsync("Segment", null, SegmentKind.Static, null);
        var template = await harness.Templates.CreateAsync(
            "Template",
            "Template subject",
            "<p>Template {{Name}}</p>",
            "Template text");

        var mailing = await harness.MailingService.CreateAsync(new CreateMailingCommand(
            null,
            template.Id,
            "From template",
            null,
            null,
            null,
            null,
            null,
            [new MailingSegmentCommand(segment.Id, true)]));

        Assert.Equal("Template subject", mailing.Subject);
        Assert.Equal("<p>Template {{Name}}</p>", mailing.HtmlBody);
        Assert.Equal("Template text", mailing.TextBody);
        Assert.Equal(template.Id, mailing.TemplateId);

        var campaigns = await harness.Campaigns.ListAsync();
        Assert.Contains(campaigns, item => item.Id == mailing.CampaignId && item.Name == "Default campaign");
    }

    [Fact]
    public async Task CreateMailing_RejectsMissingSegmentsAndDisallowedSender()
    {
        var harness = new TestHarness();
        var campaign = await harness.Campaigns.CreateAsync("Campaign");
        var segment = await harness.Segments.CreateAsync("Segment", null, SegmentKind.Static, null);

        var missingSegments = await Assert.ThrowsAsync<EmailMarketingException>(() =>
            harness.MailingService.CreateAsync(new CreateMailingCommand(
                campaign.Id,
                null,
                "No segments",
                "Subject",
                "<p>Body</p>",
                null,
                null,
                null,
                [])));

        Assert.Equal(EmailMarketingErrorKind.InvalidRequest, missingSegments.Kind);

        var disallowedSender = await Assert.ThrowsAsync<EmailMarketingException>(() =>
            harness.MailingService.CreateAsync(new CreateMailingCommand(
                campaign.Id,
                null,
                "Wrong sender",
                "Subject",
                "<p>Body</p>",
                null,
                "other@example.test",
                null,
                [new MailingSegmentCommand(segment.Id, true)])));

        Assert.Equal(EmailMarketingErrorKind.InvalidRequest, disallowedSender.Kind);
    }
}
