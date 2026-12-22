using System.Security.Cryptography;
using System.Text;

namespace EmailMarketing.Core;

public static class ClickTrackingUrlBuilder
{
    /// <summary>
    /// Проверяет, что целевая ссылка безопасна для редиректа. Отслеживаются только
    /// абсолютные HTTP(S)-ссылки; относительные, mailto:, tel: и другие схемы
    /// остаются без изменений.
    /// </summary>
    public static bool IsTrackableUrl(string? targetUrl)
    {
        return !string.IsNullOrWhiteSpace(targetUrl) &&
               Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    public static string? Build(EmailMarketingOptions options, string token, string? targetUrl)
    {
        if (!options.ClickTrackingEnabled ||
            string.IsNullOrWhiteSpace(token) ||
            !IsTrackableUrl(targetUrl))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(options.ClickTrackingSigningKey))
        {
            throw EmailMarketingException.Validation(
                "EmailMarketing:ClickTrackingSigningKey is required when click tracking is enabled.");
        }

        if (!Uri.TryCreate(options.PublicBaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
        {
            throw EmailMarketingException.Validation(
                "EmailMarketing:PublicBaseUrl must be an absolute http(s) URL before sending email.");
        }

        var baseUrl = options.PublicBaseUrl.TrimEnd('/');
        var path = string.IsNullOrWhiteSpace(options.ClickTrackingPath)
            ? "/email-marketing/click"
            : "/" + options.ClickTrackingPath.Trim().Trim('/');
        var separator = path.Contains('?') ? '&' : '?';
        var signature = ComputeSignature(token, targetUrl!, options.ClickTrackingSigningKey);

        return $"{baseUrl}{path}{separator}" +
               $"token={Uri.EscapeDataString(token)}" +
               $"&url={Uri.EscapeDataString(targetUrl!)}" +
               $"&sig={Uri.EscapeDataString(signature)}";
    }

    public static bool Validate(
        EmailMarketingOptions options,
        string? token,
        string? targetUrl,
        string? signature)
    {
        if (string.IsNullOrWhiteSpace(token) ||
            !IsTrackableUrl(targetUrl) ||
            string.IsNullOrWhiteSpace(signature) ||
            string.IsNullOrWhiteSpace(options.ClickTrackingSigningKey))
        {
            return false;
        }

        var expected = ComputeSignature(token, targetUrl!, options.ClickTrackingSigningKey);
        return FixedTimeEquals(expected, signature);
    }

    private static string ComputeSignature(string token, string targetUrl, string signingKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(signingKey));
        var data = Encoding.UTF8.GetBytes(token + "\n" + targetUrl);
        return Base64UrlEncode(hmac.ComputeHash(data));
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static bool FixedTimeEquals(string expected, string provided)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }
}
