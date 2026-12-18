using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public Task<EmailTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Templates.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<EmailTemplate>> ListTemplatesAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Templates
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default)
    {
        _db.Templates.Add(template);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateTemplateAsync(EmailTemplate template, CancellationToken cancellationToken = default)
    {
        _db.Templates.Update(template);
        await SaveChangesAsync(cancellationToken);
    }
}
