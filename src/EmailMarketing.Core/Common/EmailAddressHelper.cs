using System.Net.Mail;

namespace EmailMarketing.Core;

public static class EmailAddressHelper
{
    public static string Normalize(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw EmailMarketingException.Validation("Email address is required.");
        }

        if (!MailAddress.TryCreate(email.Trim(), out var address) || string.IsNullOrWhiteSpace(address.Address))
        {
            throw EmailMarketingException.Validation($"'{email}' is not a valid email address.");
        }

        return address.Address.Trim().ToLowerInvariant();
    }

    public static void EnsureAllowedSender(string fromEmail, EmailMarketingOptions options)
    {
        var normalized = Normalize(fromEmail);

        if (options.AllowedFromEmails.Count == 0)
        {
            return;
        }

        if (!options.AllowedFromEmails.Any(item =>
                string.Equals(Normalize(item), normalized, StringComparison.OrdinalIgnoreCase)))
        {
            throw EmailMarketingException.Validation(
                $"Sender '{fromEmail}' is not in EmailMarketing:AllowedFromEmails.");
        }
    }
}
