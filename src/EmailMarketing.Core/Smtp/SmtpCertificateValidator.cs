using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace EmailMarketing.Core;

public static class SmtpCertificateValidator
{
    public static bool Validate(
        X509Certificate? certificate,
        SslPolicyErrors errors,
        string? trustedThumbprint)
    {
        if (errors == SslPolicyErrors.None)
        {
            return true;
        }

        if (certificate is null)
        {
            return false;
        }

        // Pinning is a trust decision for the certificate chain only. It must not hide a
        // hostname mismatch: the certificate still has to belong to the configured SMTP host.
        if ((errors & (SslPolicyErrors.RemoteCertificateNameMismatch |
                       SslPolicyErrors.RemoteCertificateNotAvailable)) != 0)
        {
            return false;
        }

        var expected = NormalizeThumbprint(trustedThumbprint);
        if (expected is null)
        {
            return false;
        }

        var provided = NormalizeThumbprint(certificate.GetCertHashString());
        if (!string.Equals(expected, provided, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        using var parsed = X509CertificateLoader.LoadCertificate(certificate.GetRawCertData());
        var now = DateTime.UtcNow;
        return now >= parsed.NotBefore.ToUniversalTime() && now <= parsed.NotAfter.ToUniversalTime();
    }

    public static string? NormalizeThumbprint(string? thumbprint)
    {
        if (string.IsNullOrWhiteSpace(thumbprint))
        {
            return null;
        }

        var characters = thumbprint
            .Where(character =>
                !char.IsWhiteSpace(character) &&
                character is not (':' or '-'))
            .ToArray();

        if (characters.Length != 40 || characters.Any(character => !Uri.IsHexDigit(character)))
        {
            return null;
        }

        return new string(characters).ToUpperInvariant();
    }
}
