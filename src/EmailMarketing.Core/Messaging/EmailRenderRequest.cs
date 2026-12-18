namespace EmailMarketing.Core;

public sealed record EmailRenderRequest(
    string Subject,
    string HtmlBody,
    string? TextBody,
    string Email,
    string? Name,
    IReadOnlyDictionary<string, string>? Attributes,
    string PublicToken,
    bool TrackOpens = true,
    bool TrackClicks = true);
