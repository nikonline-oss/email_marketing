namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task<Contact?> GetContactAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _contacts.TryGetValue(id, out var contact);
            return Task.FromResult(contact);
        }
    }

    public Task<Contact?> GetContactByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            var contact = _contacts.Values.FirstOrDefault(item =>
                string.Equals(item.Email, email, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(contact);
        }
    }

    public Task<IReadOnlyList<Contact>> ListContactsAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Contact> result = _contacts.Values
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_contacts.Values.Any(item =>
                    string.Equals(item.Email, contact.Email, StringComparison.OrdinalIgnoreCase)))
            {
                throw EmailMarketingException.Conflict($"Contact '{contact.Email}' already exists.");
            }

            _contacts[contact.Id] = contact;
        }

        return Task.CompletedTask;
    }

    public Task UpdateContactAsync(Contact contact, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_contacts.Values.Any(item =>
                    item.Id != contact.Id &&
                    string.Equals(item.Email, contact.Email, StringComparison.OrdinalIgnoreCase)))
            {
                throw EmailMarketingException.Conflict($"Contact '{contact.Email}' already exists.");
            }

            _contacts[contact.Id] = contact;
        }

        return Task.CompletedTask;
    }
}
