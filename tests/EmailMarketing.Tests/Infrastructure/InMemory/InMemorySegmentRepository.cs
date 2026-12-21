using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class InMemorySegmentRepository
    : InMemoryRepositoryBase<Segment>, ISegmentRepository
{
    private readonly IContactRepository _contacts;
    private readonly Dictionary<Guid, HashSet<Guid>> _segmentContacts = new();

    public InMemorySegmentRepository(IContactRepository contacts)
    {
        _contacts = contacts;
    }

    public Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Segment>> ListSegmentsAsync(CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            IReadOnlyList<Segment> result = Items.Values
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            Items[segment.Id] = segment;
            _segmentContacts.TryAdd(segment.Id, new HashSet<Guid>());
        }

        return Task.CompletedTask;
    }

    public Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            Items[segment.Id] = segment;
        }

        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(
        Segment segment,
        CancellationToken cancellationToken = default)
    {
        var contacts = await _contacts.ListContactsAsync(cancellationToken);

        if (segment.Kind == SegmentKind.Dynamic)
        {
            return contacts
                .Where(item => SegmentMatcher.Matches(item, segment.Rules))
                .ToList();
        }

        HashSet<Guid>? ids;
        lock (Sync)
        {
            _segmentContacts.TryGetValue(segment.Id, out ids);
        }

        return ids is null
            ? []
            : contacts.Where(item => ids.Contains(item.Id)).ToList();
    }

    public Task AddContactToStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (!_segmentContacts.TryGetValue(segmentId, out var ids))
            {
                ids = [];
                _segmentContacts[segmentId] = ids;
            }

            ids.Add(contactId);
        }

        return Task.CompletedTask;
    }

    public Task RemoveContactFromStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        lock (Sync)
        {
            if (_segmentContacts.TryGetValue(segmentId, out var ids))
            {
                ids.Remove(contactId);
            }
        }

        return Task.CompletedTask;
    }
}
