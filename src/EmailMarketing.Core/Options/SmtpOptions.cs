namespace EmailMarketing.Core;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public bool UseStartTls { get; set; } = true;

    public bool UseSsl { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Optional SHA-1 thumbprint. When set, a certificate with this exact thumbprint is accepted
    /// even if its chain is not trusted (for example, a self-signed internal SMTP server).
    /// Hostname and certificate validity period are still checked.
    /// </summary>
    public string? TrustedCertificateThumbprint { get; set; }

    public int TimeoutSeconds { get; set; } = 60;

    public string? ReplyToEmail { get; set; }

    public string? ReplyToName { get; set; }
}
