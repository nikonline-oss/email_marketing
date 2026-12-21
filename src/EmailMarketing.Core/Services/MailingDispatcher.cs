using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailMarketing.Core;

public sealed class MailingDispatcher
{
    private readonly IMailingRepository _mailings;
    private readonly IMailingRecipientRepository _recipients;
    private readonly IContactRepository _contacts;
    private readonly ISegmentRepository _segments;
    private readonly EmailMarketingOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly MailingValidator _validator;
    private readonly EmailTemplateRenderer _renderer;
    private readonly EmailTokenGenerator _tokenGenerator;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<MailingDispatcher> _logger;

    public MailingDispatcher(
        IMailingRepository mailings,
        IMailingRecipientRepository recipients,
        IContactRepository contacts,
        ISegmentRepository segments,
        IOptions<EmailMarketingOptions> options,
        TimeProvider timeProvider,
        MailingValidator validator,
        EmailTemplateRenderer renderer,
        EmailTokenGenerator tokenGenerator,
        IEmailSender emailSender,
        ILogger<MailingDispatcher> logger)
    {
        _mailings = mailings;
        _recipients = recipients;
        _contacts = contacts;
        _segments = segments;
        _options = options.Value;
        _timeProvider = timeProvider;
        _validator = validator;
        _renderer = renderer;
        _tokenGenerator = tokenGenerator;
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>
    /// Starts a mailing explicitly: prepares the recipient queue and moves the
    /// mailing to Sending. A background worker, or the next ProcessDueAsync call,
    /// performs the actual delivery.
    /// </summary>
    public async Task<Mailing> StartNowAsync(Guid mailingId, CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();

        if (!await _mailings.TryBeginPreparingAsync(mailingId, now, cancellationToken))
        {
            var current = await _mailings.GetMailingAsync(mailingId, cancellationToken)
                ?? throw EmailMarketingException.NotFound($"Mailing '{mailingId}' was not found.");

            throw EmailMarketingException.Conflict(
                $"Mailing is in status '{current.Status}' and cannot be started now.");
        }

        try
        {
            await PrepareClaimedAsync(mailingId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            await TryMarkFailedAsync(mailingId, exception.Message, cancellationToken);
            throw;
        }

        return await _mailings.GetMailingAsync(mailingId, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Mailing '{mailingId}' was not found.");
    }

    /// <summary>
    /// One background-worker iteration: prepares all due scheduled mailings and
    /// sends due recipients of all mailings in Sending. Returns the number of
    /// emails accepted by the transport during this iteration.
    /// </summary>
    public async Task<int> ProcessDueAsync(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var dueMailings = await _mailings.GetDueMailingsAsync(now, cancellationToken);

        foreach (var dueMailing in dueMailings)
        {
            if (!await _mailings.TryBeginPreparingAsync(dueMailing.Id, now, cancellationToken))
            {
                continue;
            }

            try
            {
                await PrepareClaimedAsync(dueMailing.Id, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Could not prepare mailing {MailingId}. The mailing is marked as Failed.",
                    dueMailing.Id);
                await TryMarkFailedAsync(dueMailing.Id, exception.Message, cancellationToken);
            }
        }

        var sendingMailings = await _mailings.GetSendingMailingsAsync(cancellationToken);
        var sentCount = 0;

        foreach (var mailing in sendingMailings)
        {
            try
            {
                sentCount += await DeliverAsync(mailing.Id, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not process queue of mailing {MailingId}.", mailing.Id);
            }
        }

        return sentCount;
    }

    private async Task PrepareClaimedAsync(Guid mailingId, CancellationToken cancellationToken)
    {
        var mailing = await _mailings.GetMailingAsync(mailingId, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Mailing '{mailingId}' was not found.");

        var plan = await _validator.ValidateForSendAsync(mailing, cancellationToken);
        var now = _timeProvider.GetUtcNow();

        var includeIds = mailing.Segments
            .Where(item => item.Include)
            .Select(item => item.SegmentId)
            .ToHashSet();

        var excludeIds = mailing.Segments
            .Where(item => !item.Include)
            .Select(item => item.SegmentId)
            .ToHashSet();

        var segments = plan.Segments.ToDictionary(item => item.Id);
        var excludedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var excludedContactIds = new HashSet<Guid>();

        foreach (var segmentId in excludeIds)
        {
            if (!segments.TryGetValue(segmentId, out var segment))
            {
                continue;
            }

            var contacts = await _segments.ResolveSegmentContactsAsync(segment, cancellationToken);
            foreach (var contact in contacts)
            {
                excludedEmails.Add(contact.Email);
                excludedContactIds.Add(contact.Id);
            }
        }

        var includedContacts = new Dictionary<string, Contact>(StringComparer.OrdinalIgnoreCase);

        foreach (var segmentId in includeIds)
        {
            if (!segments.TryGetValue(segmentId, out var segment))
            {
                continue;
            }

            var contacts = await _segments.ResolveSegmentContactsAsync(segment, cancellationToken);
            foreach (var contact in contacts)
            {
                var normalizedEmail = contact.Email.Trim().ToLowerInvariant();
                if (excludedContactIds.Contains(contact.Id) ||
                    excludedEmails.Contains(normalizedEmail) ||
                    IsBlocked(contact))
                {
                    continue;
                }

                includedContacts.TryAdd(normalizedEmail, contact);
            }
        }

        if (includedContacts.Count == 0)
        {
            throw EmailMarketingException.Validation(
                "No eligible recipients remain after applying segments, exclusions, blacklist, unsubscribe and consent rules.");
        }

        var usedTokens = new HashSet<string>(StringComparer.Ordinal);
        var recipients = new List<MailingRecipient>(includedContacts.Count);

        foreach (var contact in includedContacts.Values.OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase))
        {
            string token;
            do
            {
                token = _tokenGenerator.CreateToken();
            }
            while (!usedTokens.Add(token));

            recipients.Add(new MailingRecipient
            {
                MailingId = mailing.Id,
                ContactId = contact.Id,
                Email = contact.Email,
                Name = contact.Name,
                Attributes = new Dictionary<string, string>(contact.Attributes, StringComparer.OrdinalIgnoreCase),
                PublicToken = token,
                Status = RecipientStatus.Pending,
                NextAttemptAt = now,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await _recipients.AddRecipientsAsync(mailing.Id, recipients, cancellationToken);

        mailing.Status = MailingStatus.Sending;
        mailing.StartedAt = now;
        mailing.QueueBuiltAt = now;
        mailing.CompletedAt = null;
        mailing.LastError = null;
        mailing.UpdatedAt = now;
        await _mailings.UpdateMailingAsync(mailing, cancellationToken);
    }

    private async Task<int> DeliverAsync(Guid mailingId, CancellationToken cancellationToken)
    {
        var sentCount = 0;
        var maxAttempts = Math.Max(1, _options.MaxSendAttempts);
        var batchSize = Math.Max(1, _options.RecipientsBatchSize);

        while (!cancellationToken.IsCancellationRequested)
        {
            var mailing = await _mailings.GetMailingAsync(mailingId, cancellationToken);
            if (mailing is null || mailing.Status != MailingStatus.Sending)
            {
                break;
            }

            var now = _timeProvider.GetUtcNow();
            var batch = await _recipients.GetDueRecipientsAsync(
                mailingId,
                now,
                batchSize,
                cancellationToken);

            if (batch.Count == 0)
            {
                break;
            }

            var stopBecauseStatusChanged = false;

            foreach (var recipient in batch)
            {
                var currentMailing = await _mailings.GetMailingAsync(mailingId, cancellationToken);
                if (currentMailing is null || currentMailing.Status != MailingStatus.Sending)
                {
                    stopBecauseStatusChanged = true;
                    break;
                }

                var contact = await _contacts.GetContactAsync(recipient.ContactId, cancellationToken);
                if (contact is null || IsBlocked(contact))
                {
                    await MarkSkippedAsync(
                        recipient,
                        "Contact was removed, unsubscribed, blacklisted or lost consent after the queue was built.",
                        cancellationToken);
                    continue;
                }

                var attemptTime = _timeProvider.GetUtcNow();

                try
                {
                    var rendered = _renderer.Render(new EmailRenderRequest(
                        currentMailing.Subject,
                        currentMailing.HtmlBody,
                        currentMailing.TextBody,
                        recipient.Email,
                        recipient.Name,
                        recipient.Attributes,
                        recipient.PublicToken));

                    await _emailSender.SendAsync(
                        new EmailMessage(
                            currentMailing.FromEmail,
                            currentMailing.FromName,
                            recipient.Email,
                            recipient.Name,
                            rendered.Subject,
                            rendered.HtmlBody,
                            rendered.TextBody,
                            rendered.UnsubscribeUrl),
                        cancellationToken);

                    recipient.Attempts++;
                    recipient.Status = RecipientStatus.Sent;
                    recipient.SentAt = attemptTime;
                    recipient.NextAttemptAt = null;
                    recipient.LastError = null;
                    recipient.UpdatedAt = attemptTime;
                    await _recipients.UpdateRecipientAsync(recipient, cancellationToken);
                    sentCount++;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    recipient.Attempts++;
                    recipient.LastError = Truncate(exception.Message, 2000);
                    recipient.UpdatedAt = attemptTime;

                    if (recipient.Attempts >= maxAttempts)
                    {
                        recipient.Status = RecipientStatus.Failed;
                        recipient.NextAttemptAt = null;
                    }
                    else
                    {
                        recipient.Status = RecipientStatus.Pending;
                        recipient.NextAttemptAt = attemptTime + GetRetryDelay(recipient.Attempts);
                    }

                    await _recipients.UpdateRecipientAsync(recipient, cancellationToken);
                    _logger.LogWarning(
                        exception,
                        "Could not send mailing {MailingId} to {Email}; attempt {Attempt} of {MaxAttempts}.",
                        mailingId,
                        recipient.Email,
                        recipient.Attempts,
                        maxAttempts);
                }
            }

            if (stopBecauseStatusChanged)
            {
                break;
            }
        }

        await CompleteIfFinishedAsync(mailingId, cancellationToken);
        return sentCount;
    }

    private async Task CompleteIfFinishedAsync(Guid mailingId, CancellationToken cancellationToken)
    {
        var mailing = await _mailings.GetMailingAsync(mailingId, cancellationToken);
        if (mailing is null)
        {
            return;
        }

        if (mailing.Status == MailingStatus.Cancelled)
        {
            await SkipPendingRecipientsAsync(mailingId, cancellationToken);
            return;
        }

        if (mailing.Status != MailingStatus.Sending)
        {
            return;
        }

        var recipients = await _recipients.ListRecipientsAsync(mailingId, cancellationToken);
        if (recipients.Any(item => item.Status == RecipientStatus.Pending))
        {
            return;
        }

        var sentCount = recipients.Count(item => item.Status == RecipientStatus.Sent);
        var newStatus = sentCount > 0 ? MailingStatus.Sent : MailingStatus.Failed;
        var lastError = newStatus == MailingStatus.Failed
            ? recipients.Count == 0
                ? "Mailing has no queued recipients."
                : "No emails were delivered."
            : null;

        await _mailings.TrySetMailingStatusAsync(
            mailingId,
            MailingStatus.Sending,
            newStatus,
            lastError,
            _timeProvider.GetUtcNow(),
            cancellationToken);
    }

    private async Task SkipPendingRecipientsAsync(Guid mailingId, CancellationToken cancellationToken)
    {
        var recipients = await _recipients.ListRecipientsAsync(mailingId, cancellationToken);
        var pending = recipients
            .Where(item => item.Status == RecipientStatus.Pending)
            .ToList();

        if (pending.Count == 0)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        foreach (var recipient in pending)
        {
            recipient.Status = RecipientStatus.Skipped;
            recipient.LastError = "Mailing was cancelled.";
            recipient.NextAttemptAt = null;
            recipient.UpdatedAt = now;
        }

        await _recipients.UpdateRecipientsAsync(pending, cancellationToken);
    }

    private async Task MarkSkippedAsync(
        MailingRecipient recipient,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        recipient.Status = RecipientStatus.Skipped;
        recipient.LastError = Truncate(reason, 2000);
        recipient.NextAttemptAt = null;
        recipient.UpdatedAt = now;
        await _recipients.UpdateRecipientAsync(recipient, cancellationToken);
    }

    private async Task TryMarkFailedAsync(
        Guid mailingId,
        string error,
        CancellationToken cancellationToken)
    {
        try
        {
            await _mailings.TrySetMailingStatusAsync(
                mailingId,
                MailingStatus.Preparing,
                MailingStatus.Failed,
                Truncate(error, 4000),
                _timeProvider.GetUtcNow(),
                cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not mark mailing {MailingId} as Failed.", mailingId);
        }
    }

    private bool IsBlocked(Contact contact)
    {
        return contact.IsBlacklisted ||
               contact.IsUnsubscribed ||
               (_options.RequireConsent && contact.ConsentStatus != ConsentStatus.Confirmed);
    }

    private TimeSpan GetRetryDelay(int attempt)
    {
        var baseDelay = _options.RetryDelay > TimeSpan.Zero
            ? _options.RetryDelay
            : TimeSpan.FromMinutes(1);

        return TimeSpan.FromTicks(Math.Min(baseDelay.Ticks * Math.Max(1, attempt), TimeSpan.FromDays(1).Ticks));
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
