using EmailMarketing.Core;
using EmailMarketing.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.Tests;

public sealed class EntityFrameworkRepositoryTests
{
    [Fact]
    public async Task PersistsJsonFieldsSegmentsRecipientsAndStatuses()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var dbOptions = new DbContextOptionsBuilder<EmailMarketingDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new EmailMarketingDbContext(dbOptions);
        await db.Database.EnsureCreatedAsync();
        var repository = new EntityFrameworkEmailMarketingRepository(db);

        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        var campaign = new Campaign
        {
            Name = "Campaign",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddCampaignAsync(campaign);

        var contact = new Contact
        {
            Email = "user@example.test",
            Name = "User",
            Attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["city"] = "Москва"
            },
            ConsentStatus = ConsentStatus.Confirmed,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddContactAsync(contact);

        var dynamicSegment = new Segment
        {
            Name = "Dynamic",
            Kind = SegmentKind.Dynamic,
            Rules =
            [
                new SegmentRule
                {
                    Field = "attr:city",
                    Operator = SegmentRuleOperator.Equals,
                    Value = "Москва"
                }
            ],
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddSegmentAsync(dynamicSegment);

        var resolved = await repository.ResolveSegmentContactsAsync(dynamicSegment);
        Assert.Equal(contact.Id, Assert.Single(resolved).Id);

        var staticSegment = new Segment
        {
            Name = "Static",
            Kind = SegmentKind.Static,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddSegmentAsync(staticSegment);
        await repository.AddContactToStaticSegmentAsync(staticSegment.Id, contact.Id);
        var staticMembers = await repository.ResolveSegmentContactsAsync(staticSegment);
        Assert.Equal(contact.Id, Assert.Single(staticMembers).Id);

        var mailing = new Mailing
        {
            CampaignId = campaign.Id,
            Name = "Mailing",
            Subject = "Subject",
            FromEmail = "noreply@example.test",
            FromName = "Example",
            HtmlBody = "<p>Body</p>",
            TextBody = "Body",
            Segments =
            [
                new MailingSegment { SegmentId = staticSegment.Id, Include = true }
            ],
            Status = MailingStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddMailingAsync(mailing);

        var loaded = await repository.GetMailingAsync(mailing.Id);
        Assert.NotNull(loaded);
        Assert.Equal(staticSegment.Id, Assert.Single(loaded.Segments).SegmentId);

        var recipient = new MailingRecipient
        {
            MailingId = mailing.Id,
            ContactId = contact.Id,
            Email = contact.Email,
            Name = contact.Name,
            Attributes = new Dictionary<string, string>(contact.Attributes, StringComparer.OrdinalIgnoreCase),
            PublicToken = "token",
            Status = RecipientStatus.Pending,
            NextAttemptAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddRecipientsAsync(mailing.Id, [recipient, recipient]);

        var queued = await repository.GetDueRecipientsAsync(mailing.Id, now, 10);
        var queuedRecipient = Assert.Single(queued);
        Assert.Equal("token", queuedRecipient.PublicToken);
        Assert.Equal("Москва", queuedRecipient.Attributes["city"]);

        Assert.True(await repository.TryBeginPreparingAsync(mailing.Id, now));
        Assert.Equal(MailingStatus.Preparing, (await repository.GetMailingAsync(mailing.Id))!.Status);

        loaded!.Status = MailingStatus.Sending;
        await repository.UpdateMailingAsync(loaded);
        Assert.Equal(MailingStatus.Sending, (await repository.GetMailingAsync(mailing.Id))!.Status);

        queuedRecipient.Status = RecipientStatus.Sent;
        queuedRecipient.SentAt = now;
        queuedRecipient.ClickedAt = now;
        queuedRecipient.ClickCount = 2;
        await repository.UpdateRecipientAsync(queuedRecipient);
        var persistedRecipient = Assert.Single(await repository.ListRecipientsAsync(mailing.Id));
        Assert.Equal(RecipientStatus.Sent, persistedRecipient.Status);
        Assert.Equal(now, persistedRecipient.ClickedAt);
        Assert.Equal(2, persistedRecipient.ClickCount);

        var scheduled = new Mailing
        {
            CampaignId = campaign.Id,
            Name = "Scheduled",
            Subject = "Scheduled",
            FromEmail = "noreply@example.test",
            HtmlBody = "<p>Later</p>",
            Status = MailingStatus.Scheduled,
            ScheduledAt = now.AddMinutes(5),
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddMailingAsync(scheduled);

        var due = await repository.GetDueMailingsAsync(now.AddMinutes(10));
        Assert.Equal(scheduled.Id, Assert.Single(due).Id);
    }
}
