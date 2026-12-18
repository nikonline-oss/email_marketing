using System.Net;
using System.Text.RegularExpressions;
using EmailMarketing.Core;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Tests;

public sealed class ClickTrackingTests
{
    [Fact]
    public void SignedClickUrl_ValidatesAndRejectsTampering()
    {
        var options = CreateOptions();
        var url = ClickTrackingUrlBuilder.Build(options, "token-1", "https://target.example/landing?a=1&b=2");

        Assert.NotNull(url);
        var query = ParseQuery(url!);
        Assert.Equal("token-1", query["token"]);
        Assert.Equal("https://target.example/landing?a=1&b=2", query["url"]);
        Assert.True(ClickTrackingUrlBuilder.Validate(options, query["token"], query["url"], query["sig"]));
        Assert.False(ClickTrackingUrlBuilder.Validate(
            options,
            query["token"],
            "https://target.example/landing?changed=1",
            query["sig"]));
        Assert.False(ClickTrackingUrlBuilder.Validate(options, query["token"], query["url"], "invalid"));
    }

    [Fact]
    public void Build_ReturnsNullWhenDisabledOrTargetIsNotHttp()
    {
        var disabled = CreateOptions();
        disabled.ClickTrackingEnabled = false;
        Assert.Null(ClickTrackingUrlBuilder.Build(disabled, "token", "https://target.example"));

        var enabled = CreateOptions();
        Assert.Null(ClickTrackingUrlBuilder.Build(enabled, "token", "mailto:user@example.test"));
        Assert.Null(ClickTrackingUrlBuilder.Build(enabled, "token", "/relative/path"));
    }

    [Fact]
    public void Build_RequiresSigningKeyWhenEnabled()
    {
        var options = CreateOptions();
        options.ClickTrackingSigningKey = string.Empty;

        Assert.Throws<EmailMarketingException>(() =>
            ClickTrackingUrlBuilder.Build(options, "token", "https://target.example"));
    }

    [Fact]
    public void Renderer_RewritesHtmlLinksToSignedClickUrl()
    {
        var options = CreateOptions();
        var renderer = new EmailTemplateRenderer(Options.Create(options));

        var result = renderer.Render(new EmailRenderRequest(
            "Subject",
            "<p><a href=\"https://target.example/landing?a=1&amp;b=2\">Go</a></p>",
            null,
            "user@example.test",
            null,
            null,
            "token-1",
            TrackOpens: false));

        Assert.Contains("/email-marketing/click?token=token-1", result.HtmlBody);
        var clickUrl = ExtractClickUrl(result.HtmlBody);
        var query = ParseQuery(clickUrl);
        Assert.Equal("https://target.example/landing?a=1&b=2", query["url"]);
        Assert.True(ClickTrackingUrlBuilder.Validate(options, query["token"], query["url"], query["sig"]));
    }

    [Fact]
    public void Renderer_KeepsLinksWhenClickTrackingIsDisabledForMessage()
    {
        var options = CreateOptions();
        var renderer = new EmailTemplateRenderer(Options.Create(options));

        var result = renderer.Render(new EmailRenderRequest(
            "Subject",
            "<p><a href=\"https://target.example/landing\">Go</a></p>",
            null,
            "user@example.test",
            null,
            null,
            "token-1",
            TrackOpens: false,
            TrackClicks: false));

        Assert.DoesNotContain("email-marketing/click", result.HtmlBody);
        Assert.Contains("href=\"https://target.example/landing\"", result.HtmlBody);
    }

    private static EmailMarketingOptions CreateOptions()
    {
        return new EmailMarketingOptions
        {
            PublicBaseUrl = "https://example.test",
            ClickTrackingEnabled = true,
            ClickTrackingPath = "/email-marketing/click",
            ClickTrackingSigningKey = "test-click-signing-key"
        };
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var query = new Uri(url).Query.TrimStart('?');
        return query
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(
                parts => Uri.UnescapeDataString(parts[0]),
                parts => parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty,
                StringComparer.Ordinal);
    }

    private static string ExtractClickUrl(string html)
    {
        var match = Regex.Match(html, "href=\"([^\"]*email-marketing/click[^\"]*)\"");
        Assert.True(match.Success);
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
