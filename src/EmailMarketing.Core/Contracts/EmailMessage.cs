namespace EmailMarketing.Core;

public sealed record EmailMessage(
    string FromEmail,
    string? FromName,
    string ToEmail,
    string? ToName,
    string Subject,
    string HtmlBody,
    string? TextBody,
    string? UnsubscribeUrl = null);
