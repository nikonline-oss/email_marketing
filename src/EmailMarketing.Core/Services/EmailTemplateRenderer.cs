using System.Net;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

public sealed class EmailTemplateRenderer
{
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    private static readonly Regex LinkHrefRegex = new(
        @"<a\b[^>]*?\bhref\s*=\s*(?<quote>[""'])(?<url>.*?)\k<quote>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private readonly EmailMarketingOptions _options;

    public EmailTemplateRenderer(IOptions<EmailMarketingOptions> options)
    {
        _options = options.Value;
    }

    public RenderedEmail Render(EmailRenderRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.PublicToken))
        {
            throw EmailMarketingException.Validation("A public token is required to render an email.");
        }

        var unsubscribeUrl = BuildPublicUrl(_options.UnsubscribePath, request.PublicToken);
        var openPixelUrl = _options.OpenTrackingEnabled && request.TrackOpens
            ? BuildPublicUrl(_options.OpenTrackingPath, request.PublicToken)
            : null;

        var tokens = BuildTokens(request, unsubscribeUrl, openPixelUrl);
        var html = request.HtmlBody;

        if (!ContainsToken(html, "UnsubscribeUrl") && !string.IsNullOrWhiteSpace(_options.UnsubscribeFooterHtml))
        {
            html = InsertBeforeBodyEnd(html, _options.UnsubscribeFooterHtml.Trim());
        }

        if (openPixelUrl is not null)
        {
            if (!ContainsToken(html, "OpenPixelUrl"))
            {
                var pixel = $"<img src=\"{Html.Encode(openPixelUrl)}\" width=\"1\" height=\"1\" alt=\"\" style=\"display:none\" />";
                html = InsertBeforeBodyEnd(html, pixel);
            }
        }

        var text = request.TextBody;
        if (!string.IsNullOrWhiteSpace(text) &&
            !ContainsToken(text, "UnsubscribeUrl") &&
            !string.IsNullOrWhiteSpace(_options.UnsubscribeFooterText))
        {
            text = $"{text.TrimEnd()}{Environment.NewLine}{Environment.NewLine}{_options.UnsubscribeFooterText}";
        }

        var subject = ReplaceTokens(request.Subject, tokens, encodeForHtml: false)
            .Replace("\r", " ")
            .Replace("\n", " ");

        var renderedHtml = ReplaceTokens(html, tokens, encodeForHtml: true);
        if (_options.ClickTrackingEnabled && request.TrackClicks)
        {
            renderedHtml = WrapClickTrackingLinks(renderedHtml, request.PublicToken);
        }

        return new RenderedEmail(
            subject.Trim(),
            renderedHtml,
            string.IsNullOrWhiteSpace(text)
                ? null
                : ReplaceTokens(text, tokens, encodeForHtml: false),
            unsubscribeUrl);
    }

    private string WrapClickTrackingLinks(string html, string publicToken)
    {
        return LinkHrefRegex.Replace(html, match =>
        {
            var quote = match.Groups["quote"].Value;
            var rawUrl = match.Groups["url"].Value;
            var targetUrl = WebUtility.HtmlDecode(rawUrl);

            if (!ClickTrackingUrlBuilder.IsTrackableUrl(targetUrl))
            {
                return match.Value;
            }

            var clickUrl = ClickTrackingUrlBuilder.Build(_options, publicToken, targetUrl);
            if (clickUrl is null)
            {
                return match.Value;
            }

            var oldValue = quote + rawUrl + quote;
            var newValue = quote + Html.Encode(clickUrl) + quote;
            return match.Value.Replace(oldValue, newValue, StringComparison.Ordinal);
        });
    }

    private Dictionary<string, string> BuildTokens(
        EmailRenderRequest request,
        string unsubscribeUrl,
        string? openPixelUrl)
    {
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Name"] = request.Name ?? string.Empty,
            ["Email"] = request.Email,
            ["UnsubscribeUrl"] = unsubscribeUrl
        };

        if (openPixelUrl is not null)
        {
            tokens["OpenPixelUrl"] = openPixelUrl;
        }

        if (request.Attributes is not null)
        {
            foreach (var pair in request.Attributes)
            {
                tokens[$"Attribute.{pair.Key}"] = pair.Value;
                tokens[$"Attr.{pair.Key}"] = pair.Value;
            }
        }

        return tokens;
    }

    private string BuildPublicUrl(string path, string token)
    {
        if (!Uri.TryCreate(_options.PublicBaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw EmailMarketingException.Validation(
                "EmailMarketing:PublicBaseUrl must be an absolute http(s) URL before sending email.");
        }

        var baseUrl = _options.PublicBaseUrl.TrimEnd('/');
        var normalizedPath = path.StartsWith('/') ? path : $"/{path}";
        var separator = normalizedPath.Contains('?') ? '&' : '?';
        return $"{baseUrl}{normalizedPath}{separator}token={Uri.EscapeDataString(token)}";
    }

    private static string ReplaceTokens(
        string value,
        IReadOnlyDictionary<string, string> tokens,
        bool encodeForHtml)
    {
        return TokenRegex.Replace(value, match =>
        {
            var tokenName = match.Groups[1].Value;

            if (!tokens.TryGetValue(tokenName, out var tokenValue))
            {
                if (tokenName.StartsWith("Attribute.", StringComparison.OrdinalIgnoreCase) ||
                    tokenName.StartsWith("Attr.", StringComparison.OrdinalIgnoreCase))
                {
                    return string.Empty;
                }

                return match.Value;
            }

            return encodeForHtml
                ? Html.Encode(tokenValue)
                : tokenValue;
        });
    }

    private static bool ContainsToken(string value, string tokenName)
    {
        var pattern = $@"\{{\s*{Regex.Escape(tokenName)}\s*\}}";
        return Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase);
    }

    private static string InsertBeforeBodyEnd(string html, string fragment)
    {
        var bodyEnd = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        if (bodyEnd < 0)
        {
            return $"{html.TrimEnd()}{Environment.NewLine}{fragment}";
        }

        return html[..bodyEnd] + fragment + Environment.NewLine + html[bodyEnd..];
    }

    private static readonly Regex TokenRegex = new(
        @"\{\{\s*([A-Za-z0-9_.:-]+)\s*\}\}",
        RegexOptions.Compiled);
}
