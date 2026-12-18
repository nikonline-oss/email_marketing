namespace EmailMarketing.Core;

public sealed partial class InMemoryEmailMarketingRepository
{
    public Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _segments.TryGetValue(id, out var segment);
            return Task.FromResult(segment);
        }
    }

    public Task<IReadOnlyList<Segment>> ListSegmentsAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            IReadOnlyList<Segment> result = _segments.Values
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _segments[segment.Id] = segment;
            _segmentContacts.TryAdd(segment.Id, new HashSet<Guid>());
        }

        return Task.CompletedTask;
    }

    public Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            _segments[segment.Id] = segment;
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(
        Segment segment,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (segment.Kind == SegmentKind.Dynamic)
            {
                IReadOnlyList<Contact> dynamicResult = _contacts.Values
                    .Where(item => SegmentMatcher.Matches(item, segment.Rules))
                    .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                return Task.FromResult(dynamicResult);
            }

            var contactIds = _segmentContacts.TryGetValue(segment.Id, out var ids)
                ? ids
                : [];

            IReadOnlyList<Contact> staticResult = contactIds
                .Select(id => _contacts.TryGetValue(id, out var contact) ? contact : null)
                .Where(contact => contact is not null)
                .Cast<Contact>()
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult(staticResult);
        }
    }

    public Task AddContactToStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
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
        lock (_sync)
        {
            if (_segmentContacts.TryGetValue(segmentId, out var ids))
            {
                ids.Remove(contactId);
            }
        }

        return Task.CompletedTask;
    }
}
