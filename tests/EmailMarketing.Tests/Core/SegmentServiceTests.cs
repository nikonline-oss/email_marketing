using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class SegmentServiceTests
{
    [Fact]
    public async Task DynamicSegment_AppliesAllRules()
    {
        var harness = new TestHarness();
        await harness.Contacts.CreateAsync("alice@example.test", "Alice", new Dictionary<string, string> { ["city"] = "Москва" });
        await harness.Contacts.CreateAsync("alex@example.test", "Alex", new Dictionary<string, string> { ["city"] = "Москва" });
        await harness.Contacts.CreateAsync("bob@example.test", "Bob", new Dictionary<string, string> { ["city"] = "Казань" });

        var segment = await harness.Segments.CreateAsync(
            "Moscow Alice",
            null,
            SegmentKind.Dynamic,
            [
                new SegmentRule
                {
                    Field = "attr:city",
                    Operator = SegmentRuleOperator.Equals,
                    Value = "Москва"
                },
                new SegmentRule
                {
                    Field = "name",
                    Operator = SegmentRuleOperator.StartsWith,
                    Value = "Al"
                }
            ]);

        var members = await harness.Segments.GetMembersAsync(segment.Id);

        Assert.Equal(2, members.Count);
        Assert.All(members, contact => Assert.StartsWith("Al", contact.Name));
    }

    [Fact]
    public async Task StaticSegment_AcceptsMembersAndRejectsRules()
    {
        var harness = new TestHarness();
        var contact = await harness.Contacts.CreateAsync("user@example.test", "User");

        var segment = await harness.Segments.CreateAsync("Static", null, SegmentKind.Static, null);
        await harness.Segments.AddContactAsync(segment.Id, contact.Id);

        var members = await harness.Segments.GetMembersAsync(segment.Id);
        Assert.Equal(contact.Id, Assert.Single(members).Id);

        var exception = await Assert.ThrowsAsync<EmailMarketingException>(() =>
            harness.Segments.CreateAsync(
                "Bad static",
                null,
                SegmentKind.Static,
                [new SegmentRule { Field = "name", Operator = SegmentRuleOperator.Exists }]));

        Assert.Equal(EmailMarketingErrorKind.InvalidRequest, exception.Kind);
    }

    [Fact]
    public async Task UnknownDynamicRuleField_IsRejected()
    {
        var harness = new TestHarness();

        var exception = await Assert.ThrowsAsync<EmailMarketingException>(() =>
            harness.Segments.CreateAsync(
                "Bad rule",
                null,
                SegmentKind.Dynamic,
                [new SegmentRule { Field = "unknown-field", Operator = SegmentRuleOperator.Equals, Value = "x" }]));

        Assert.Equal(EmailMarketingErrorKind.InvalidRequest, exception.Kind);
    }
}
