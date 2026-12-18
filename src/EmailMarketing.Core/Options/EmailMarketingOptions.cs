namespace EmailMarketing.Core;

public sealed class EmailMarketingOptions
{
    public string DefaultFromEmail { get; set; } = string.Empty;

    public string? DefaultFromName { get; set; }

    public List<string> AllowedFromEmails { get; set; } = [];

    public string PublicBaseUrl { get; set; } = string.Empty;

    public string UnsubscribePath { get; set; } = "/email-marketing/unsubscribe";

    public string OpenTrackingPath { get; set; } = "/email-marketing/open";

    public bool OpenTrackingEnabled { get; set; } = true;

    public string ClickTrackingPath { get; set; } = "/email-marketing/click";

    public bool ClickTrackingEnabled { get; set; }

    /// <summary>
    /// Secret used to sign click-tracking redirect URLs. Keep it out of source control.
    /// Required when click tracking is enabled.
    /// </summary>
    public string ClickTrackingSigningKey { get; set; } = string.Empty;

    public bool RequireConsent { get; set; }

    public bool EnableBackgroundWorker { get; set; } = true;

    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(10);

    public int RecipientsBatchSize { get; set; } = 50;

    public int MaxSendAttempts { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(5);

    public string UnsubscribeFooterHtml { get; set; } =
        """
        <p style="margin-top:24px;font-size:12px;line-height:1.4;color:#6b7280">Вы получили это письмо, потому что подписаны на рассылку. <a href="{{UnsubscribeUrl}}" style="color:#2563eb">Отписаться</a></p>
        """;

    public string UnsubscribeFooterText { get; set; } =
        "Вы получили это письмо, потому что подписаны на рассылку. Отписаться: {{UnsubscribeUrl}}";

    public SmtpOptions Smtp { get; set; } = new();
}
