namespace EmailMarketing.Core;

/// <summary>
/// In-process фасад над сервисами email-маркетинга. Предназначен для
/// приложений, которые используют модуль напрямую, без HTTP API.
/// </summary>
public sealed class EmailMarketingClient
{
    private readonly CampaignService _campaigns;
    private readonly ContactService _contacts;
    private readonly SegmentService _segments;
    private readonly TemplateService _templates;
    private readonly MailingService _mailings;
    private readonly MailingDispatcher _dispatcher;
    private readonly EmailMarketingSettingsManager _settings;

    public EmailMarketingClient(
        CampaignService campaigns,
        ContactService contacts,
        SegmentService segments,
        TemplateService templates,
        MailingService mailings,
        MailingDispatcher dispatcher,
        EmailMarketingSettingsManager settings)
    {
        _campaigns = campaigns;
        _contacts = contacts;
        _segments = segments;
        _templates = templates;
        _mailings = mailings;
        _dispatcher = dispatcher;
        _settings = settings;
    }

    // Кампании

    public async Task<List<CampaignResponse>> GetCampaignsAsync(CancellationToken cancellationToken = default) =>
        (await _campaigns.ListAsync(cancellationToken))
            .Select(CampaignResponse.From)
            .ToList();

    public async Task<CampaignResponse> GetCampaignAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        CampaignResponse.From(await _campaigns.GetAsync(id, cancellationToken));

    public async Task<CampaignResponse> CreateCampaignAsync(
        CreateCampaignRequest request,
        CancellationToken cancellationToken = default) =>
        CampaignResponse.From(await _campaigns.CreateAsync(
            request.Name,
            request.Description,
            cancellationToken));

    public async Task<CampaignResponse> UpdateCampaignAsync(
        Guid id,
        UpdateCampaignRequest request,
        CancellationToken cancellationToken = default) =>
        CampaignResponse.From(await _campaigns.UpdateAsync(
            id,
            request.Name,
            request.Description,
            request.IsActive,
            cancellationToken));

    // Контакты

    public async Task<List<ContactResponse>> GetContactsAsync(CancellationToken cancellationToken = default) =>
        (await _contacts.ListAsync(cancellationToken))
            .Select(ContactResponse.From)
            .ToList();

    public async Task<ContactResponse> GetContactAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        ContactResponse.From(await _contacts.GetAsync(id, cancellationToken));

    public async Task<ContactResponse> CreateContactAsync(
        CreateContactRequest request,
        CancellationToken cancellationToken = default) =>
        ContactResponse.From(await _contacts.CreateAsync(
            request.Email,
            request.Name,
            request.Attributes,
            request.ConsentStatus,
            cancellationToken));

    public async Task<ContactResponse> UpdateContactAsync(
        Guid id,
        UpdateContactRequest request,
        CancellationToken cancellationToken = default) =>
        ContactResponse.From(await _contacts.UpdateAsync(
            id,
            request.Email,
            request.Name,
            request.Attributes,
            request.IsUnsubscribed,
            request.IsBlacklisted,
            request.ConsentStatus,
            cancellationToken));

    // Сегменты

    public async Task<List<SegmentResponse>> GetSegmentsAsync(CancellationToken cancellationToken = default) =>
        (await _segments.ListAsync(cancellationToken))
            .Select(SegmentResponse.From)
            .ToList();

    public async Task<SegmentResponse> GetSegmentAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        SegmentResponse.From(await _segments.GetAsync(id, cancellationToken));

    public async Task<SegmentResponse> CreateSegmentAsync(
        CreateSegmentRequest request,
        CancellationToken cancellationToken = default) =>
        SegmentResponse.From(await _segments.CreateAsync(
            request.Name,
            request.Description,
            request.Kind,
            request.Rules,
            cancellationToken));

    public async Task<SegmentResponse> UpdateSegmentAsync(
        Guid id,
        UpdateSegmentRequest request,
        CancellationToken cancellationToken = default) =>
        SegmentResponse.From(await _segments.UpdateAsync(
            id,
            request.Name,
            request.Description,
            request.Rules,
            cancellationToken));

    public async Task<List<ContactResponse>> GetSegmentMembersAsync(
        Guid segmentId,
        CancellationToken cancellationToken = default) =>
        (await _segments.GetMembersAsync(segmentId, cancellationToken))
            .Select(ContactResponse.From)
            .ToList();

    public Task AddContactToSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default) =>
        _segments.AddContactAsync(segmentId, contactId, cancellationToken);

    public Task RemoveContactFromSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default) =>
        _segments.RemoveContactAsync(segmentId, contactId, cancellationToken);

    // Шаблоны

    public async Task<List<TemplateResponse>> GetTemplatesAsync(CancellationToken cancellationToken = default) =>
        (await _templates.ListAsync(cancellationToken))
            .Select(TemplateResponse.From)
            .ToList();

    public async Task<TemplateResponse> GetTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        TemplateResponse.From(await _templates.GetAsync(id, cancellationToken));

    public async Task<TemplateResponse> CreateTemplateAsync(
        CreateTemplateRequest request,
        CancellationToken cancellationToken = default) =>
        TemplateResponse.From(await _templates.CreateAsync(
            request.Name,
            request.Subject,
            request.HtmlBody,
            request.TextBody,
            request.Description,
            cancellationToken));

    public async Task<TemplateResponse> UpdateTemplateAsync(
        Guid id,
        UpdateTemplateRequest request,
        CancellationToken cancellationToken = default) =>
        TemplateResponse.From(await _templates.UpdateAsync(
            id,
            request.Name,
            request.Subject,
            request.HtmlBody,
            request.TextBody,
            request.Description,
            cancellationToken));

    // Настройки

    public Task<EmailMarketingSettingsResponse> GetSettingsAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ToSettingsResponse(_settings.GetSnapshot()));

    public async Task<EmailMarketingSettingsResponse> UpdateSettingsAsync(
        UpdateEmailMarketingSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        var options = BuildOptions(request, _settings.GetSnapshot());
        await _settings.UpdateAsync(options, cancellationToken);
        return ToSettingsResponse(_settings.GetSnapshot());
    }

    // Рассылки

    public async Task<List<MailingResponse>> GetMailingsAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default) =>
        (await _mailings.ListAsync(campaignId, cancellationToken))
            .Select(MailingResponse.From)
            .ToList();

    public async Task<MailingResponse> GetMailingAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        MailingResponse.From(await _mailings.GetAsync(id, cancellationToken));

    public async Task<MailingResponse> CreateMailingAsync(
        CreateMailingRequest request,
        CancellationToken cancellationToken = default) =>
        MailingResponse.From(await _mailings.CreateAsync(ToCreateCommand(request), cancellationToken));

    public async Task<MailingResponse> UpdateMailingAsync(
        Guid id,
        UpdateMailingRequest request,
        CancellationToken cancellationToken = default) =>
        MailingResponse.From(await _mailings.UpdateDraftAsync(
            id,
            ToUpdateCommand(request),
            cancellationToken));

    public async Task<MailingResponse> ScheduleMailingAsync(
        Guid id,
        ScheduleMailingRequest request,
        CancellationToken cancellationToken = default) =>
        MailingResponse.From(await _mailings.ScheduleAsync(
            id,
            request.ScheduledAt,
            cancellationToken));

    public async Task<MailingResponse> SendMailingNowAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        MailingResponse.From(await _mailings.SendNowAsync(id, cancellationToken));

    public Task PauseMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        _mailings.PauseAsync(id, cancellationToken);

    public Task ResumeMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        _mailings.ResumeAsync(id, cancellationToken);

    public Task CancelMailingAsync(Guid id, CancellationToken cancellationToken = default) =>
        _mailings.CancelAsync(id, cancellationToken);

    public Task SendTestAsync(
        Guid id,
        TestMailingRequest request,
        CancellationToken cancellationToken = default) =>
        _mailings.SendTestAsync(
            id,
            new TestSendCommand(request.ToEmail, request.Name, request.Attributes),
            cancellationToken);

    public Task<MailingStatistics> GetMailingStatisticsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _mailings.GetStatisticsAsync(id, cancellationToken);

    public async Task<List<RecipientResponse>> GetMailingRecipientsAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        (await _mailings.GetRecipientsAsync(id, cancellationToken))
            .Select(RecipientResponse.From)
            .ToList();

    /// <summary>
    /// Обрабатывает наступившие запланированные рассылки и ожидающих получателей без
    /// фонового воркера. Полезно в консольных приложениях и собственных планировщиках.
    /// </summary>
    public Task<int> ProcessDueAsync(CancellationToken cancellationToken = default) =>
        _dispatcher.ProcessDueAsync(cancellationToken);

    private static CreateMailingCommand ToCreateCommand(CreateMailingRequest request) => new(
        request.CampaignId,
        request.TemplateId,
        request.Name,
        request.Subject,
        request.HtmlBody,
        request.TextBody,
        request.FromEmail,
        request.FromName,
        request.Segments?
            .Select(item => new MailingSegmentCommand(item.SegmentId, item.Include))
            .ToList() ?? []);

    private static UpdateMailingCommand ToUpdateCommand(UpdateMailingRequest request) => new(
        request.CampaignId,
        request.Name,
        request.Subject,
        request.HtmlBody,
        request.TextBody,
        request.FromEmail,
        request.FromName,
        request.Segments?
            .Select(item => new MailingSegmentCommand(item.SegmentId, item.Include))
            .ToList() ?? []);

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

        return values
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(EmailAddressHelper.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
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

    private static EmailMarketingSettingsResponse ToSettingsResponse(EmailMarketingOptions options)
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
