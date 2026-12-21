using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed class EntityFrameworkTemplateRepository
    : EntityFrameworkRepositoryBase<EmailTemplate>, IEmailTemplateRepository
{
    public EntityFrameworkTemplateRepository(EmailMarketingDbContext db)
        : base(db)
    {
    }

    public Task<EmailTemplate?> GetTemplateAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public async Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(
        CancellationToken cancellationToken = default)
    {
        return await Items
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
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
