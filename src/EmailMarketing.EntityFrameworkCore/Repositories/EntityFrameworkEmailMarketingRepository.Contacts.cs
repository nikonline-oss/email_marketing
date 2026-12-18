using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Contacts.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<Contact?> GetContactByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _db.Contacts.AsNoTracking().FirstOrDefaultAsync(item => item.Email == email, cancellationToken);

    public async Task<IReadOnlyList<Contact>> ListContactsAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Contacts
            .AsNoTracking()
            .OrderBy(item => item.Email)
            .ToListAsync(cancellationToken);
    }

    public async Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        _db.Contacts.Add(contact);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        _db.Contacts.Update(contact);
        await SaveChangesAsync(cancellationToken);
    }
}
