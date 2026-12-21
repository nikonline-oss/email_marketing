namespace EmailMarketing.EntityFrameworkCore;

public interface IContactRepository
{
    Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Contact?> GetContactByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ListContactsAsync(CancellationToken cancellationToken = default);

    Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default);

    Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default);
}
