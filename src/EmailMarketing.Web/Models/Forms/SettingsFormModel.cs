using System.ComponentModel.DataAnnotations;
using EmailMarketing.AspNetCore;

namespace EmailMarketing.Web.Models;

public sealed class SettingsFormModel
{
    [Required(ErrorMessage = "Укажите email отправителя по умолчанию.")]
    [EmailAddress(ErrorMessage = "Некорректный email отправителя.")]
    public string DefaultFromEmail { get; set; } = string.Empty;

    public string? DefaultFromName { get; set; }

    public string AllowedFromEmails { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите публичный адрес API.")]
    public string PublicBaseUrl { get; set; } = string.Empty;

    public bool OpenTrackingEnabled { get; set; }

    public bool ClickTrackingEnabled { get; set; }

    public bool RequireConsent { get; set; }

    public bool EnableBackgroundWorker { get; set; }

    [Range(1, 86400, ErrorMessage = "Интервал опроса должен быть от 1 секунды.")]
    public int PollingIntervalSeconds { get; set; }

    [Range(1, 1000, ErrorMessage = "Размер пачки должен быть не меньше 1.")]
    public int RecipientsBatchSize { get; set; }

    [Range(1, 20, ErrorMessage = "Число попыток должно быть от 1 до 20.")]
    public int MaxSendAttempts { get; set; }

    [Range(1, 86400, ErrorMessage = "Задержка повтора должна быть не меньше 1 секунды.")]
    public int RetryDelaySeconds { get; set; }

    public string? UnsubscribeFooterHtml { get; set; }

    public string? UnsubscribeFooterText { get; set; }

    [Required(ErrorMessage = "Укажите SMTP-хост.")]
    public string SmtpHost { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Порт должен быть от 1 до 65535.")]
    public int SmtpPort { get; set; } = 587;

    public bool SmtpUseStartTls { get; set; }

    public bool SmtpUseSsl { get; set; }

    public string? SmtpUserName { get; set; }

    public string? SmtpPassword { get; set; }

    public string? SmtpTrustedCertificateThumbprint { get; set; }

    [Range(1, 3600, ErrorMessage = "Таймаут SMTP должен быть не меньше 1 секунды.")]
    public int SmtpTimeoutSeconds { get; set; } = 60;

    [EmailAddress(ErrorMessage = "Некорректный email для ответа.")]
    public string? SmtpReplyToEmail { get; set; }

    public string? SmtpReplyToName { get; set; }

    public bool SmtpPasswordConfigured { get; set; }

    public static SettingsFormModel From(EmailMarketingSettingsResponse response)
    {
        return new SettingsFormModel
        {
            DefaultFromEmail = response.DefaultFromEmail,
            DefaultFromName = response.DefaultFromName,
            AllowedFromEmails = string.Join(Environment.NewLine, response.AllowedFromEmails),
            PublicBaseUrl = response.PublicBaseUrl,
            OpenTrackingEnabled = response.OpenTrackingEnabled,
            ClickTrackingEnabled = response.ClickTrackingEnabled,
            RequireConsent = response.RequireConsent,
            EnableBackgroundWorker = response.EnableBackgroundWorker,
            PollingIntervalSeconds = Math.Max(1, (int)response.PollingInterval.TotalSeconds),
            RecipientsBatchSize = response.RecipientsBatchSize,
            MaxSendAttempts = response.MaxSendAttempts,
            RetryDelaySeconds = Math.Max(1, (int)response.RetryDelay.TotalSeconds),
            UnsubscribeFooterHtml = response.UnsubscribeFooterHtml,
            UnsubscribeFooterText = response.UnsubscribeFooterText,
            SmtpHost = response.Smtp.Host,
            SmtpPort = response.Smtp.Port,
            SmtpUseStartTls = response.Smtp.UseStartTls,
            SmtpUseSsl = response.Smtp.UseSsl,
            SmtpUserName = response.Smtp.UserName,
            SmtpPassword = null,
            SmtpTrustedCertificateThumbprint = response.Smtp.TrustedCertificateThumbprint,
            SmtpTimeoutSeconds = response.Smtp.TimeoutSeconds,
            SmtpReplyToEmail = response.Smtp.ReplyToEmail,
            SmtpReplyToName = response.Smtp.ReplyToName,
            SmtpPasswordConfigured = response.Smtp.PasswordConfigured
        };
    }

    public UpdateEmailMarketingSettingsRequest ToRequest()
    {
        return new UpdateEmailMarketingSettingsRequest(
            DefaultFromEmail.Trim(),
            string.IsNullOrWhiteSpace(DefaultFromName) ? null : DefaultFromName.Trim(),
            ParseAllowedFromEmails(),
            PublicBaseUrl.Trim(),
            OpenTrackingEnabled,
            ClickTrackingEnabled,
            RequireConsent,
            EnableBackgroundWorker,
            TimeSpan.FromSeconds(PollingIntervalSeconds),
            RecipientsBatchSize,
            MaxSendAttempts,
            TimeSpan.FromSeconds(RetryDelaySeconds),
            UnsubscribeFooterHtml ?? string.Empty,
            UnsubscribeFooterText ?? string.Empty,
            new UpdateSmtpSettingsRequest(
                SmtpHost.Trim(),
                SmtpPort,
                SmtpUseStartTls,
                SmtpUseSsl,
                string.IsNullOrWhiteSpace(SmtpUserName) ? null : SmtpUserName.Trim(),
                string.IsNullOrWhiteSpace(SmtpPassword) ? null : SmtpPassword,
                string.IsNullOrWhiteSpace(SmtpTrustedCertificateThumbprint)
                    ? null
                    : SmtpTrustedCertificateThumbprint.Trim(),
                SmtpTimeoutSeconds,
                string.IsNullOrWhiteSpace(SmtpReplyToEmail) ? null : SmtpReplyToEmail.Trim(),
                string.IsNullOrWhiteSpace(SmtpReplyToName) ? null : SmtpReplyToName.Trim()));
    }

    private List<string> ParseAllowedFromEmails()
    {
        return (AllowedFromEmails ?? string.Empty)
            .Split(
                new[] { '\r', '\n', ',', ';' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }
}
