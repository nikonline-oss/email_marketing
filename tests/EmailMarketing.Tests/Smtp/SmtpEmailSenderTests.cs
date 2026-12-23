using System.Text;
using EmailMarketing.Core;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EmailMarketing.Tests;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task SmtpSender_SendsMessageThroughSmtpServer()
    {
        await using var server = new TestSmtpServer();

        var options = new EmailMarketingOptions
        {
            Smtp = new SmtpOptions
            {
                Host = "127.0.0.1",
                Port = server.Port,
                UseStartTls = false,
                UseSsl = false,
                TimeoutSeconds = 10
            }
        };

        var sender = new SmtpEmailSender(Microsoft.Extensions.Options.Options.Create(options));

        await sender.SendAsync(new EmailMessage(
            "noreply@example.test",
            "Example",
            "user@example.test",
            "User",
            "SMTP test",
            "<p>Hello SMTP</p>",
            "Hello SMTP",
            "https://example.test/email-marketing/unsubscribe?token=abc"));

        var rawMessage = await server.ReadMessageAsync().WaitAsync(TimeSpan.FromSeconds(10));
        var message = MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(rawMessage)));

        Assert.Equal("SMTP test", message.Subject);
        Assert.Equal("user@example.test", message.To.Mailboxes.Single().Address);
        Assert.Equal("noreply@example.test", message.From.Mailboxes.Single().Address);
        Assert.NotNull(message.MessageId);
        Assert.Contains("@example.test", message.MessageId);
        Assert.NotNull(message.HtmlBody);
        Assert.Contains("Hello SMTP", message.HtmlBody);
        Assert.NotNull(message.Headers["List-Unsubscribe"]);
    }
}
