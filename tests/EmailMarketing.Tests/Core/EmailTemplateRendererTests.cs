using EmailMarketing.Core;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Tests;

public sealed class EmailTemplateRendererTests
{
    [Fact]
    public void Render_PersonalizesHtmlSubjectFooterAndOpenPixel()
    {
        var harness = new TestHarness();
        var renderer = new EmailTemplateRenderer(Microsoft.Extensions.Options.Options.Create(harness.Options));

        var result = renderer.Render(new EmailRenderRequest(
            "Hi {{Name}}",
            "<div>{{Name}} / {{Email}} / {{Attribute.city}} / {{Attribute.missing}}</div>",
            "Hi {{Name}}",
            "user@example.test",
            "A&B <x>",
            new Dictionary<string, string> { ["city"] = "Москва" },
            "token-1"));

        Assert.Equal("Hi A&B <x>", result.Subject);
        Assert.Contains("A&amp;B &lt;x&gt;", result.HtmlBody);
        Assert.Contains("Москва", result.HtmlBody);
        Assert.Contains("user@example.test", result.HtmlBody);
        Assert.Contains("https://example.test/email-marketing/unsubscribe?token=token-1", result.UnsubscribeUrl);
        Assert.Contains("href=\"https://example.test/email-marketing/unsubscribe?token=token-1\"", result.HtmlBody);
        Assert.Contains("https://example.test/email-marketing/open?token=token-1", result.HtmlBody);
        Assert.Contains("Отписаться", result.TextBody);
        Assert.Contains("https://example.test/email-marketing/unsubscribe?token=token-1", result.TextBody);
    }

    [Fact]
    public void Render_DoesNotAppendFooterWhenUnsubscribeTokenAlreadyExists()
    {
        var harness = new TestHarness();
        var renderer = new EmailTemplateRenderer(Microsoft.Extensions.Options.Options.Create(harness.Options));

        var result = renderer.Render(new EmailRenderRequest(
            "Subject",
            "<p>Body</p><p><a href=\"{{UnsubscribeUrl}}\">unsubscribe</a></p>",
            null,
            "user@example.test",
            null,
            null,
            "token-2",
            TrackOpens: false));

        Assert.DoesNotContain("Вы получили это письмо", result.HtmlBody);
        Assert.Equal(1, Count(result.HtmlBody, "email-marketing/unsubscribe"));
        Assert.Null(result.TextBody);
    }

    [Fact]
    public void Render_RequiresAbsolutePublicBaseUrl()
    {
        var harness = new TestHarness(options => options.PublicBaseUrl = "not-a-url");
        var renderer = new EmailTemplateRenderer(Microsoft.Extensions.Options.Options.Create(harness.Options));

        Assert.Throws<EmailMarketingException>(() => renderer.Render(new EmailRenderRequest(
            "Subject",
            "<p>Body</p>",
            null,
            "user@example.test",
            null,
            null,
            "token-3")));
    }

    private static int Count(string value, string part)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(part, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += part.Length;
        }

        return count;
    }
}
