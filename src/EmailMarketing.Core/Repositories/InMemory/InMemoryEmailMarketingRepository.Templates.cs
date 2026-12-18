namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task<EmailTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _templates.TryGetValue(id, out var template);
            return Task.FromResult(template);
        }
    }

    public Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<EmailTemplate> result = _templates.Values
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _templates[template.Id] = template;
        }

        return Task.CompletedTask;
    }

    public Task UpdateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _templates[template.Id] = template;
        }

        return Task.CompletedTask;
    }
}
