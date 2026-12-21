namespace EmailMarketing.Core;

public sealed class TemplateService
{
    private readonly IEmailTemplateRepository _templates;
    private readonly TimeProvider _timeProvider;

    public TemplateService(IEmailTemplateRepository templates, TimeProvider timeProvider)
    {
        _templates = templates;
        _timeProvider = timeProvider;
    }

    public async Task<EmailTemplate> CreateAsync(
        string name,
        string subject,
        string htmlBody,
        string? textBody = null,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var template = new EmailTemplate
        {
            Name = TextRules.RequireName(name, "Template name"),
            Description = TextRules.Optional(description),
            Subject = TextRules.Optional(subject) ?? string.Empty,
            HtmlBody = TextRules.RequireHtml(htmlBody),
            TextBody = TextRules.Optional(textBody),
            CreatedAt = now,
            UpdatedAt = now
        };

        EnsureSubjectHasNoLineBreaks(template.Subject);

        await _templates.AddTemplateAsync(template, cancellationToken);
        return template;
    }

    public Task<IReadOnlyList<EmailTemplate>> ListAsync(CancellationToken cancellationToken = default) =>
        _templates.ListTemplatesAsync(cancellationToken);

    public async Task<EmailTemplate> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _templates.GetTemplateAsync(id, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Template '{id}' was not found.");
    }

    public async Task<EmailTemplate> UpdateAsync(
        Guid id,
        string name,
        string subject,
        string htmlBody,
        string? textBody = null,
        string? description = null,
        CancellationToken cancellationToken = default)
    {
        var template = await GetAsync(id, cancellationToken);
        template.Name = TextRules.RequireName(name, "Template name");
        template.Description = TextRules.Optional(description);
        template.Subject = TextRules.Optional(subject) ?? string.Empty;
        template.HtmlBody = TextRules.RequireHtml(htmlBody);
        template.TextBody = TextRules.Optional(textBody);
        EnsureSubjectHasNoLineBreaks(template.Subject);
        template.UpdatedAt = _timeProvider.GetUtcNow();

        await _templates.UpdateTemplateAsync(template, cancellationToken);
        return template;
    }

    private static void EnsureSubjectHasNoLineBreaks(string? subject)
    {
        if (subject is not null && (subject.Contains('\r') || subject.Contains('\n')))
        {
            throw EmailMarketingException.Validation("Subject must not contain line breaks.");
        }
    }
}
