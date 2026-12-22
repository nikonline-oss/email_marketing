using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

public sealed class MailingService
{
    private readonly IMailingRepository _mailings;
    private readonly IMailingRecipientRepository _recipients;
    private readonly IEmailTemplateRepository _templates;
    private readonly EmailMarketingOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly CampaignService _campaignService;
    private readonly MailingValidator _validator;
    private readonly MailingDispatcher _dispatcher;
    private readonly EmailTemplateRenderer _renderer;
    private readonly IEmailSender _emailSender;
    private readonly EmailTokenGenerator _tokenGenerator;

    public MailingService(
        IMailingRepository mailings,
        IMailingRecipientRepository recipients,
        IEmailTemplateRepository templates,
        IOptions<EmailMarketingOptions> options,
        TimeProvider timeProvider,
        CampaignService campaignService,
        MailingValidator validator,
        MailingDispatcher dispatcher,
        EmailTemplateRenderer renderer,
        IEmailSender emailSender,
        EmailTokenGenerator tokenGenerator)
    {
        _mailings = mailings;
        _recipients = recipients;
        _templates = templates;
        _options = options.Value;
        _timeProvider = timeProvider;
        _campaignService = campaignService;
        _validator = validator;
        _dispatcher = dispatcher;
        _renderer = renderer;
        _emailSender = emailSender;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<Mailing> CreateAsync(
        CreateMailingCommand command,
        CancellationToken cancellationToken = default)
    {
        EmailTemplate? template = null;
        if (command.TemplateId is not null)
        {
            template = await _templates.GetTemplateAsync(command.TemplateId.Value, cancellationToken)
                ?? throw EmailMarketingException.NotFound($"Template '{command.TemplateId}' was not found.");
        }

        var campaign = command.CampaignId is null
            ? await _campaignService.GetOrCreateDefaultAsync(cancellationToken)
            : await _campaignService.GetAsync(command.CampaignId.Value, cancellationToken);

        var now = _timeProvider.GetUtcNow();
        var mailing = new Mailing
        {
            CampaignId = campaign.Id,
            TemplateId = template?.Id,
            Name = TextRules.RequireName(command.Name, "Mailing name"),
            FromEmail = EmailAddressHelper.Normalize(command.FromEmail ?? _options.DefaultFromEmail),
            FromName = TextRules.Optional(command.FromName) ?? TextRules.Optional(_options.DefaultFromName),
            Subject = TextRules.Optional(command.Subject ?? template?.Subject) ?? string.Empty,
            HtmlBody = command.HtmlBody ?? template?.HtmlBody ?? string.Empty,
            TextBody = TextRules.Optional(command.TextBody ?? template?.TextBody),
            Segments = BuildSegments(command.Segments),
            Status = MailingStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _validator.ValidateDraftAsync(mailing, cancellationToken);
        await _mailings.AddMailingAsync(mailing, cancellationToken);
        return mailing;
    }

    public async Task<Mailing> UpdateDraftAsync(
        Guid id,
        UpdateMailingCommand command,
        CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);
        if (mailing.Status != MailingStatus.Draft)
        {
            throw EmailMarketingException.Conflict(
                $"Only a draft mailing can be edited. Current status: {mailing.Status}.");
        }

        var campaign = await _campaignService.GetAsync(command.CampaignId, cancellationToken);
        var now = _timeProvider.GetUtcNow();

        mailing.CampaignId = campaign.Id;
        mailing.Name = TextRules.RequireName(command.Name, "Mailing name");
        mailing.FromEmail = EmailAddressHelper.Normalize(command.FromEmail);
        mailing.FromName = TextRules.Optional(command.FromName);
        mailing.Subject = TextRules.Optional(command.Subject) ?? string.Empty;
        mailing.HtmlBody = command.HtmlBody;
        mailing.TextBody = TextRules.Optional(command.TextBody);
        mailing.Segments = BuildSegments(command.Segments);
        mailing.UpdatedAt = now;

        await _validator.ValidateDraftAsync(mailing, cancellationToken);
        await _mailings.UpdateMailingAsync(mailing, cancellationToken);
        return mailing;
    }

    public Task<IReadOnlyList<Mailing>> ListAsync(
        Guid? campaignId = null,
        CancellationToken cancellationToken = default) =>
        _mailings.ListMailingsAsync(campaignId, cancellationToken);

    public async Task<Mailing> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _mailings.GetMailingAsync(id, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Mailing '{id}' was not found.");
    }

    public async Task<Mailing> ScheduleAsync(
        Guid id,
        DateTimeOffset scheduledAt,
        CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);

        if (mailing.Status is not (MailingStatus.Draft or MailingStatus.Scheduled))
        {
            throw EmailMarketingException.Conflict(
                $"Only a draft or scheduled mailing can be rescheduled. Current status: {mailing.Status}.");
        }

        var now = _timeProvider.GetUtcNow();
        if (scheduledAt <= now)
        {
            throw EmailMarketingException.Validation("ScheduledAt must be in the future.");
        }

        await _validator.ValidateForSendAsync(mailing, cancellationToken);

        mailing.Status = MailingStatus.Scheduled;
        // PostgreSQL timestamptz принимает только UTC DateTimeOffset. API
        // может получить расписание с локальным смещением клиента, поэтому
        // нормализуем сохраняемое значение здесь, а не полагаемся на вызывающего.
        mailing.ScheduledAt = scheduledAt.ToUniversalTime();
        mailing.CompletedAt = null;
        mailing.LastError = null;
        mailing.UpdatedAt = now;
        await _mailings.UpdateMailingAsync(mailing, cancellationToken);
        return mailing;
    }

    public async Task<Mailing> SendNowAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);

        if (mailing.Status is not (MailingStatus.Draft or MailingStatus.Scheduled))
        {
            throw EmailMarketingException.Conflict(
                $"Only a draft or scheduled mailing can be sent. Current status: {mailing.Status}.");
        }

        // Проверяем до захвата рассылки, чтобы ошибка конфигурации не
        // испортила черновик, который ещё можно редактировать.
        await _validator.ValidateForSendAsync(mailing, cancellationToken);
        return await _dispatcher.StartNowAsync(id, cancellationToken);
    }

    public async Task SendTestAsync(
        Guid id,
        TestSendCommand command,
        CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);
        _validator.ValidateContent(mailing);

        var toEmail = EmailAddressHelper.Normalize(command.ToEmail);
        var token = _tokenGenerator.CreateToken();
        var rendered = _renderer.Render(new EmailRenderRequest(
            mailing.Subject,
            mailing.HtmlBody,
            mailing.TextBody,
            toEmail,
            command.Name,
            command.Attributes,
            token,
            TrackOpens: false,
            TrackClicks: false));

        await _emailSender.SendAsync(
            new EmailMessage(
                mailing.FromEmail,
                mailing.FromName,
                toEmail,
                command.Name,
                rendered.Subject,
                rendered.HtmlBody,
                rendered.TextBody,
                rendered.UnsubscribeUrl),
            cancellationToken);
    }

    public async Task<Mailing> PauseAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);
        if (mailing.Status != MailingStatus.Sending)
        {
            throw EmailMarketingException.Conflict(
                $"Only a mailing in Sending status can be paused. Current status: {mailing.Status}.");
        }

        var changed = await _mailings.TrySetMailingStatusAsync(
            id,
            MailingStatus.Sending,
            MailingStatus.Paused,
            null,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        if (!changed)
        {
            throw EmailMarketingException.Conflict("The mailing status changed concurrently. Reload and try again.");
        }

        return await GetAsync(id, cancellationToken);
    }

    public async Task<Mailing> ResumeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);
        if (mailing.Status != MailingStatus.Paused)
        {
            throw EmailMarketingException.Conflict(
                $"Only a paused mailing can be resumed. Current status: {mailing.Status}.");
        }

        var changed = await _mailings.TrySetMailingStatusAsync(
            id,
            MailingStatus.Paused,
            MailingStatus.Sending,
            null,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        if (!changed)
        {
            throw EmailMarketingException.Conflict("The mailing status changed concurrently. Reload and try again.");
        }

        return await GetAsync(id, cancellationToken);
    }

    public async Task<Mailing> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var mailing = await GetAsync(id, cancellationToken);
        if (mailing.Status is not (MailingStatus.Draft or MailingStatus.Scheduled or MailingStatus.Sending or MailingStatus.Paused))
        {
            throw EmailMarketingException.Conflict(
                $"Mailing in status '{mailing.Status}' cannot be cancelled.");
        }

        var previousStatus = mailing.Status;
        var now = _timeProvider.GetUtcNow();
        var changed = await _mailings.TrySetMailingStatusAsync(
            id,
            previousStatus,
            MailingStatus.Cancelled,
            null,
            now,
            cancellationToken);

        if (!changed)
        {
            throw EmailMarketingException.Conflict("The mailing status changed concurrently. Reload and try again.");
        }

        if (previousStatus is MailingStatus.Sending or MailingStatus.Paused)
        {
            var recipients = await _recipients.ListRecipientsAsync(id, cancellationToken);
            var pending = recipients.Where(item => item.Status == RecipientStatus.Pending).ToList();

            foreach (var recipient in pending)
            {
                recipient.Status = RecipientStatus.Skipped;
                recipient.LastError = "Mailing was cancelled.";
                recipient.NextAttemptAt = null;
                recipient.UpdatedAt = now;
            }

            if (pending.Count > 0)
            {
                await _recipients.UpdateRecipientsAsync(pending, cancellationToken);
            }
        }

        return await GetAsync(id, cancellationToken);
    }

    public async Task<MailingStatistics> GetStatisticsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _ = await GetAsync(id, cancellationToken);
        var recipients = await _recipients.ListRecipientsAsync(id, cancellationToken);

        return new MailingStatistics(
            recipients.Count,
            recipients.Count(item => item.Status == RecipientStatus.Pending),
            recipients.Count(item => item.Status == RecipientStatus.Sent),
            recipients.Count(item => item.Status == RecipientStatus.Failed),
            recipients.Count(item => item.Status == RecipientStatus.Skipped),
            recipients.Count(item => item.OpenedAt is not null),
            recipients.Count(item => item.UnsubscribedAt is not null),
            recipients.Count(item => item.ClickedAt is not null),
            recipients.Sum(item => item.ClickCount));
    }

    public async Task<IReadOnlyList<MailingRecipient>> GetRecipientsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _ = await GetAsync(id, cancellationToken);
        return await _recipients.ListRecipientsAsync(id, cancellationToken);
    }

    private static List<MailingSegment> BuildSegments(IReadOnlyList<MailingSegmentCommand>? segments)
    {
        if (segments is null || segments.Count == 0)
        {
            throw EmailMarketingException.Validation(
                "At least one segment must be supplied for the mailing.");
        }

        return segments
            .Select(item => new MailingSegment
            {
                SegmentId = item.SegmentId,
                Include = item.Include
            })
            .ToList();
    }
}
