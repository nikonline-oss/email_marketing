using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemoryTemplateRepository
    : InMemoryRepositoryBase<EmailTemplate>, IEmailTemplateRepository
{
    public Task<EmailTemplate?> GetTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<EmailTemplate> result = Items.Values
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddTemplateAsync(
        EmailTemplate template,
        CancellationToken cancellationToken = default) =>
        AddAsync(template, cancellationToken);

    public Task UpdateTemplateAsync(
        EmailTemplate template,
        CancellationToken cancellationToken = default) =>
        UpdateAsync(template, cancellationToken);
}
