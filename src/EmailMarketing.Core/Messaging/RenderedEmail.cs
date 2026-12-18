namespace EmailMarketing.Core;

public sealed record RenderedEmail(
    string Subject,
    string HtmlBody,
    string? TextBody,
    string UnsubscribeUrl);
