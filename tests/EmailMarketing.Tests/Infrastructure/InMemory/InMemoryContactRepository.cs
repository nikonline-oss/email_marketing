using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemoryContactRepository
    : InMemoryRepositoryBase<Contact>, IContactRepository
{
    public Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<Contact?> GetContactByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            var contact = Items.Values.FirstOrDefault(item =>
                string.Equals(item.Email, email, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(contact);
        }
    }

    public Task<IReadOnlyList<Contact>> ListContactsAsync(CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Contact> result = Items.Values
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (Items.Values.Any(item =>
                    string.Equals(item.Email, contact.Email, StringComparison.OrdinalIgnoreCase)))
            {
                throw EmailMarketingException.Conflict($"Contact '{contact.Email}' already exists.");
            }

            Items[contact.Id] = contact;
        }

        return Task.CompletedTask;
    }

    public Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (Items.Values.Any(item =>
                    item.Id != contact.Id &&
                    string.Equals(item.Email, contact.Email, StringComparison.OrdinalIgnoreCase)))
            {
                throw EmailMarketingException.Conflict($"Contact '{contact.Email}' already exists.");
            }

            Items[contact.Id] = contact;
        }

        return Task.CompletedTask;
    }
}
