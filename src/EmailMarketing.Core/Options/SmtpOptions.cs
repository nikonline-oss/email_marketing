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
    /// Необязательный SHA-1 отпечаток. Если задан, сертификат с точно таким отпечатком
    /// принимается, даже если его цепочка не доверена (например, внутренний
    /// самоподписанный SMTP-сервер). Имя хоста и срок действия сертификата всё равно
    /// проверяются.
    /// </summary>
    public string? TrustedCertificateThumbprint { get; set; }

    public int TimeoutSeconds { get; set; } = 60;

    public string? ReplyToEmail { get; set; }

    public string? ReplyToName { get; set; }
}
