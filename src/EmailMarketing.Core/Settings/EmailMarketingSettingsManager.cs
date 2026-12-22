using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

/// <summary>
/// Хранит работающий экземпляр опций, позволяя постоянному хранилищу заменять их значения.
/// Сервисы продолжают ссылаться на тот же объект, поэтому успешное сохранение применяется
/// без пересборки DI-контейнера.
/// </summary>
public sealed class EmailMarketingSettingsManager
{
    private readonly IOptions<EmailMarketingOptions> _options;
    private readonly IEmailMarketingSettingsStore _store;
    private readonly object _sync = new();

    public EmailMarketingSettingsManager(
        IOptions<EmailMarketingOptions> options,
        IEmailMarketingSettingsStore store)
    {
        _options = options;
        _store = store;
    }

    public EmailMarketingOptions Current => _options.Value;

    public EmailMarketingOptions GetSnapshot()
    {
        lock (_sync)
        {
            return Clone(_options.Value);
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        var stored = await _store.LoadAsync(cancellationToken);
        if (stored is null)
        {
            return;
        }

        lock (_sync)
        {
            Apply(stored, _options.Value, preservePassword: false);
        }
    }

    public async Task UpdateAsync(EmailMarketingOptions source, CancellationToken cancellationToken = default)
    {
        EmailMarketingOptions snapshot;
        lock (_sync)
        {
            Apply(source, _options.Value, preservePassword: true);
            snapshot = Clone(_options.Value);
        }

        await _store.SaveAsync(snapshot, cancellationToken);
    }

    private static void Apply(
        EmailMarketingOptions source,
        EmailMarketingOptions target,
        bool preservePassword)
    {
        target.DefaultFromEmail = source.DefaultFromEmail ?? string.Empty;
        target.DefaultFromName = source.DefaultFromName;
        target.AllowedFromEmails = source.AllowedFromEmails?.ToList() ?? [];
        target.PublicBaseUrl = source.PublicBaseUrl ?? string.Empty;
        // Эти маршруты и ключ подписи click-ссылок привязаны при старте API,
        // поэтому ими владеет appsettings.json. Файл настроек может их содержать,
        // но загрузка не должна заменять конфигурацию хоста.
        target.OpenTrackingEnabled = source.OpenTrackingEnabled;
        target.ClickTrackingEnabled = source.ClickTrackingEnabled;
        target.RequireConsent = source.RequireConsent;
        target.EnableBackgroundWorker = source.EnableBackgroundWorker;
        target.PollingInterval = source.PollingInterval;
        target.RecipientsBatchSize = source.RecipientsBatchSize;
        target.MaxSendAttempts = source.MaxSendAttempts;
        target.RetryDelay = source.RetryDelay;
        target.UnsubscribeFooterHtml = source.UnsubscribeFooterHtml ?? string.Empty;
        target.UnsubscribeFooterText = source.UnsubscribeFooterText ?? string.Empty;

        var incomingSmtp = source.Smtp ?? new SmtpOptions();
        var password = preservePassword && string.IsNullOrEmpty(incomingSmtp.Password)
            ? target.Smtp?.Password ?? string.Empty
            : incomingSmtp.Password ?? string.Empty;

        target.Smtp = new SmtpOptions
        {
            Host = incomingSmtp.Host ?? string.Empty,
            Port = incomingSmtp.Port,
            UseStartTls = incomingSmtp.UseStartTls,
            UseSsl = incomingSmtp.UseSsl,
            UserName = incomingSmtp.UserName ?? string.Empty,
            Password = password,
            TrustedCertificateThumbprint = incomingSmtp.TrustedCertificateThumbprint,
            TimeoutSeconds = incomingSmtp.TimeoutSeconds,
            ReplyToEmail = incomingSmtp.ReplyToEmail,
            ReplyToName = incomingSmtp.ReplyToName
        };
    }

    private static EmailMarketingOptions Clone(EmailMarketingOptions source)
    {
        var smtp = source.Smtp ?? new SmtpOptions();

        return new EmailMarketingOptions
        {
            DefaultFromEmail = source.DefaultFromEmail ?? string.Empty,
            DefaultFromName = source.DefaultFromName,
            AllowedFromEmails = source.AllowedFromEmails?.ToList() ?? [],
            PublicBaseUrl = source.PublicBaseUrl ?? string.Empty,
            UnsubscribePath = source.UnsubscribePath ?? "/email-marketing/unsubscribe",
            OpenTrackingPath = source.OpenTrackingPath ?? "/email-marketing/open",
            ClickTrackingPath = source.ClickTrackingPath ?? "/email-marketing/click",
            OpenTrackingEnabled = source.OpenTrackingEnabled,
            ClickTrackingEnabled = source.ClickTrackingEnabled,
            RequireConsent = source.RequireConsent,
            EnableBackgroundWorker = source.EnableBackgroundWorker,
            PollingInterval = source.PollingInterval,
            RecipientsBatchSize = source.RecipientsBatchSize,
            MaxSendAttempts = source.MaxSendAttempts,
            RetryDelay = source.RetryDelay,
            UnsubscribeFooterHtml = source.UnsubscribeFooterHtml ?? string.Empty,
            UnsubscribeFooterText = source.UnsubscribeFooterText ?? string.Empty,
            Smtp = new SmtpOptions
            {
                Host = smtp.Host ?? string.Empty,
                Port = smtp.Port,
                UseStartTls = smtp.UseStartTls,
                UseSsl = smtp.UseSsl,
                UserName = smtp.UserName ?? string.Empty,
                Password = smtp.Password ?? string.Empty,
                TrustedCertificateThumbprint = smtp.TrustedCertificateThumbprint,
                TimeoutSeconds = smtp.TimeoutSeconds,
                ReplyToEmail = smtp.ReplyToEmail,
                ReplyToName = smtp.ReplyToName
            }
        };
    }
}
