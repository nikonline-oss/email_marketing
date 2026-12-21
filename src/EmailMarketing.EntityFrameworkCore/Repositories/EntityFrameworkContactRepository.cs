using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed class EntityFrameworkContactRepository
    : EntityFrameworkRepositoryBase<Contact>, IContactRepository
{
    public EntityFrameworkContactRepository(EmailMarketingDbContext db)
        : base(db)
    {
    }

    public Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<Contact?> GetContactByEmailAsync(
        string email,
        CancellationToken cancellationToken = default) =>
        Items.AsNoTracking().FirstOrDefaultAsync(item => item.Email == email, cancellationToken);

    public async Task<IReadOnlyList<Contact>> ListContactsAsync(
        CancellationToken cancellationToken = default)
    {
        return await Items
            .AsNoTracking()
            .OrderBy(item => item.Email)
            .ToListAsync(cancellationToken);
    }

    public Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default) =>
        AddAsync(contact, cancellationToken);

    public Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default) =>
        UpdateAsync(contact, cancellationToken);
}
