namespace EmailMarketing.AspNetCore;

public sealed record EmailMarketingSettingsResponse(
    string DefaultFromEmail,
    string? DefaultFromName,
    IReadOnlyList<string> AllowedFromEmails,
    string PublicBaseUrl,
    bool OpenTrackingEnabled,
    bool ClickTrackingEnabled,
    bool RequireConsent,
    bool EnableBackgroundWorker,
    TimeSpan PollingInterval,
    int RecipientsBatchSize,
    int MaxSendAttempts,
    TimeSpan RetryDelay,
    string UnsubscribeFooterHtml,
    string UnsubscribeFooterText,
    SmtpSettingsResponse Smtp);

public sealed record SmtpSettingsResponse(
    string Host,
    int Port,
    bool UseStartTls,
    bool UseSsl,
    string UserName,
    bool PasswordConfigured,
    string? TrustedCertificateThumbprint,
    int TimeoutSeconds,
    string? ReplyToEmail,
    string? ReplyToName);

public sealed record UpdateEmailMarketingSettingsRequest(
    string DefaultFromEmail,
    string? DefaultFromName,
    List<string>? AllowedFromEmails,
    string PublicBaseUrl,
    bool OpenTrackingEnabled,
    bool ClickTrackingEnabled,
    bool RequireConsent,
    bool EnableBackgroundWorker,
    TimeSpan PollingInterval,
    int RecipientsBatchSize,
    int MaxSendAttempts,
    TimeSpan RetryDelay,
    string? UnsubscribeFooterHtml,
    string? UnsubscribeFooterText,
    UpdateSmtpSettingsRequest Smtp);

public sealed record UpdateSmtpSettingsRequest(
    string Host,
    int Port,
    bool UseStartTls,
    bool UseSsl,
    string? UserName,
    string? Password,
    string? TrustedCertificateThumbprint,
    int TimeoutSeconds,
    string? ReplyToEmail,
    string? ReplyToName);
