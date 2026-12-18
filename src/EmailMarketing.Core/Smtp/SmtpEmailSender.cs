using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EmailMarketing.Core;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailMarketingOptions _options;

    public SmtpEmailSender(IOptions<EmailMarketingOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var smtp = _options.Smtp;

        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            throw new EmailDeliveryException(
                "SMTP host is not configured. Set EmailMarketing:Smtp:Host before sending.");
        }

        MimeMessage mimeMessage;

        try
        {
            mimeMessage = new MimeMessage();
            mimeMessage.From.Add(new MailboxAddress(message.FromName ?? string.Empty, message.FromEmail));
            mimeMessage.To.Add(new MailboxAddress(message.ToName ?? string.Empty, message.ToEmail));

            if (!string.IsNullOrWhiteSpace(smtp.ReplyToEmail))
            {
                mimeMessage.ReplyTo.Add(new MailboxAddress(
                    smtp.ReplyToName ?? string.Empty,
                    EmailAddressHelper.Normalize(smtp.ReplyToEmail)));
            }

            mimeMessage.Subject = message.Subject;

            if (!string.IsNullOrWhiteSpace(message.UnsubscribeUrl))
            {
                mimeMessage.Headers.Add("List-Unsubscribe", $"<{message.UnsubscribeUrl}>");
            }

            var body = new BodyBuilder
            {
                HtmlBody = message.HtmlBody
            };

            if (!string.IsNullOrWhiteSpace(message.TextBody))
            {
                body.TextBody = message.TextBody;
            }

            mimeMessage.Body = body.ToMessageBody();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new EmailDeliveryException($"Could not build the email message: {exception.Message}", exception);
        }

        using var client = new SmtpClient();
        client.ServerCertificateValidationCallback = (_, certificate, _, errors) =>
            SmtpCertificateValidator.Validate(certificate, errors, smtp.TrustedCertificateThumbprint);

        try
        {
            if (smtp.TimeoutSeconds > 0)
            {
                client.Timeout = checked((int)TimeSpan.FromSeconds(smtp.TimeoutSeconds).TotalMilliseconds);
            }

            var secureSocketOptions = smtp.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : smtp.UseStartTls
                    ? SecureSocketOptions.StartTlsWhenAvailable
                    : SecureSocketOptions.None;

            await client.ConnectAsync(smtp.Host, smtp.Port, secureSocketOptions, cancellationToken);

            if (!string.IsNullOrWhiteSpace(smtp.UserName))
            {
                await client.AuthenticateAsync(smtp.UserName, smtp.Password, cancellationToken);
            }

            await client.SendAsync(new SmtpSendRequest(mimeMessage), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new EmailDeliveryException($"SMTP send failed: {exception.Message}", exception);
        }
        finally
        {
            if (client.IsConnected)
            {
                try
                {
                    await client.DisconnectAsync(true, CancellationToken.None);
                }
                catch
                {
                    // The message has already been sent or the connection is broken.
                }
            }
        }
    }
}
