using EmailMarketing.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EmailMarketing.AspNetCore;

internal static class SettingsEndpoints
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/settings", (EmailMarketingSettingsManager manager) =>
            Results.Ok(ToResponse(manager.GetSnapshot())));

        api.MapPut("/settings", async (
            UpdateEmailMarketingSettingsRequest request,
            EmailMarketingSettingsManager manager,
            CancellationToken cancellationToken) =>
        {
            var options = BuildOptions(request, manager.GetSnapshot());
            await manager.UpdateAsync(options, cancellationToken);
            return Results.Ok(ToResponse(manager.GetSnapshot()));
        });
    }

    private static EmailMarketingOptions BuildOptions(
        UpdateEmailMarketingSettingsRequest request,
        EmailMarketingOptions current)
    {
        if (request.Smtp is null)
        {
            throw EmailMarketingException.Validation("SMTP settings are required.");
        }

        var options = current;
        options.DefaultFromEmail = EmailAddressHelper.Normalize(request.DefaultFromEmail);
        options.DefaultFromName = Clean(request.DefaultFromName);
        options.AllowedFromEmails = NormalizeAllowedFromEmails(request.AllowedFromEmails);
        options.PublicBaseUrl = NormalizePublicBaseUrl(request.PublicBaseUrl);
        options.OpenTrackingEnabled = request.OpenTrackingEnabled;
        options.ClickTrackingEnabled = request.ClickTrackingEnabled;
        options.RequireConsent = request.RequireConsent;
        options.EnableBackgroundWorker = request.EnableBackgroundWorker;
        options.PollingInterval = request.PollingInterval;
        options.RecipientsBatchSize = request.RecipientsBatchSize;
        options.MaxSendAttempts = request.MaxSendAttempts;
        options.RetryDelay = request.RetryDelay;
        options.UnsubscribeFooterHtml = request.UnsubscribeFooterHtml ?? string.Empty;
        options.UnsubscribeFooterText = request.UnsubscribeFooterText ?? string.Empty;

        if (options.AllowedFromEmails.Count > 0 &&
            !options.AllowedFromEmails.Contains(options.DefaultFromEmail, StringComparer.OrdinalIgnoreCase))
        {
            throw EmailMarketingException.Validation(
                "DefaultFromEmail must be included in AllowedFromEmails.");
        }

        if (options.PollingInterval <= TimeSpan.Zero)
        {
            throw EmailMarketingException.Validation("PollingInterval must be greater than zero.");
        }

        if (options.RetryDelay <= TimeSpan.Zero)
        {
            throw EmailMarketingException.Validation("RetryDelay must be greater than zero.");
        }

        if (options.RecipientsBatchSize < 1)
        {
            throw EmailMarketingException.Validation("RecipientsBatchSize must be at least 1.");
        }

        if (options.MaxSendAttempts < 1)
        {
            throw EmailMarketingException.Validation("MaxSendAttempts must be at least 1.");
        }

        if (string.IsNullOrWhiteSpace(request.Smtp.Host))
        {
            throw EmailMarketingException.Validation("SMTP host is required.");
        }

        if (request.Smtp.Port is < 1 or > 65535)
        {
            throw EmailMarketingException.Validation("SMTP port must be between 1 and 65535.");
        }

        if (request.Smtp.TimeoutSeconds < 1)
        {
            throw EmailMarketingException.Validation("SMTP timeout must be at least 1 second.");
        }

        string? trustedThumbprint = null;
        if (!string.IsNullOrWhiteSpace(request.Smtp.TrustedCertificateThumbprint))
        {
            trustedThumbprint = SmtpCertificateValidator.NormalizeThumbprint(
                request.Smtp.TrustedCertificateThumbprint);
            if (trustedThumbprint is null)
            {
                throw EmailMarketingException.Validation(
                    "TrustedCertificateThumbprint must be a SHA-1 certificate thumbprint (40 hexadecimal characters).");
            }
        }

        options.Smtp = new SmtpOptions
        {
            Host = request.Smtp.Host.Trim(),
            Port = request.Smtp.Port,
            UseStartTls = request.Smtp.UseStartTls,
            UseSsl = request.Smtp.UseSsl,
            UserName = request.Smtp.UserName?.Trim() ?? string.Empty,
            Password = request.Smtp.Password ?? string.Empty,
            TrustedCertificateThumbprint = trustedThumbprint,
            TimeoutSeconds = request.Smtp.TimeoutSeconds,
            ReplyToEmail = string.IsNullOrWhiteSpace(request.Smtp.ReplyToEmail)
                ? null
                : EmailAddressHelper.Normalize(request.Smtp.ReplyToEmail),
            ReplyToName = Clean(request.Smtp.ReplyToName)
        };

        return options;
    }

    private static List<string> NormalizeAllowedFromEmails(List<string>? values)
    {
        if (values is null || values.Count == 0)
        {
            return [];
        }

        var normalized = values
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(EmailAddressHelper.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return normalized;
    }

    private static string NormalizePublicBaseUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw EmailMarketingException.Validation(
                "PublicBaseUrl must be an absolute http(s) URL.");
        }

        return value.Trim().TrimEnd('/');
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static EmailMarketingSettingsResponse ToResponse(EmailMarketingOptions options)
    {
        var smtp = options.Smtp;

        return new EmailMarketingSettingsResponse(
            options.DefaultFromEmail,
            options.DefaultFromName,
            options.AllowedFromEmails.ToList(),
            options.PublicBaseUrl,
            options.OpenTrackingEnabled,
            options.ClickTrackingEnabled,
            options.RequireConsent,
            options.EnableBackgroundWorker,
            options.PollingInterval,
            options.RecipientsBatchSize,
            options.MaxSendAttempts,
            options.RetryDelay,
            options.UnsubscribeFooterHtml,
            options.UnsubscribeFooterText,
            new SmtpSettingsResponse(
                smtp.Host,
                smtp.Port,
                smtp.UseStartTls,
                smtp.UseSsl,
                smtp.UserName,
                !string.IsNullOrEmpty(smtp.Password),
                smtp.TrustedCertificateThumbprint,
                smtp.TimeoutSeconds,
                smtp.ReplyToEmail,
                smtp.ReplyToName));
    }
}
