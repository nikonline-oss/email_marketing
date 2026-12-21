using EmailMarketing.Core;

namespace EmailMarketing.AspNetCore;

public sealed record CreateTemplateRequest(
    string Name,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    string? Description = null);

public sealed record UpdateTemplateRequest(
    string Name,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    string? Description = null);

public sealed record TemplateResponse(
    Guid Id,
    string Name,
    string? Description,
    string Subject,
    string HtmlBody,
    string? TextBody,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static TemplateResponse From(EmailTemplate template) => new(
        template.Id,
        template.Name,
        template.Description,
        template.Subject,
        template.HtmlBody,
        template.TextBody,
        template.CreatedAt,
        template.UpdatedAt);
}
