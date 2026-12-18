using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed partial class EntityFrameworkEmailMarketingRepository
{
    public Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Segments.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Segment>> ListSegmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Segments
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        _db.Segments.Add(segment);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default)
    {
        _db.Segments.Update(segment);
        await SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(
        Segment segment,
        CancellationToken cancellationToken = default)
    {
        if (segment.Kind == SegmentKind.Dynamic)
        {
            var contacts = await _db.Contacts.AsNoTracking().ToListAsync(cancellationToken);
            return contacts
                .Where(item => SegmentMatcher.Matches(item, segment.Rules))
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var contactIds = await _db.SegmentMemberships
            .AsNoTracking()
            .Where(item => item.SegmentId == segment.Id)
            .Select(item => item.ContactId)
            .ToListAsync(cancellationToken);

        if (contactIds.Count == 0)
        {
            return [];
        }

        return await _db.Contacts
            .AsNoTracking()
            .Where(item => contactIds.Contains(item.Id))
            .OrderBy(item => item.Email)
            .ToListAsync(cancellationToken);
    }

    public async Task AddContactToStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _db.SegmentMemberships
            .AnyAsync(item => item.SegmentId == segmentId && item.ContactId == contactId, cancellationToken);

        if (!exists)
        {
            _db.SegmentMemberships.Add(new SegmentMembership
            {
                SegmentId = segmentId,
                ContactId = contactId
            });
            await SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RemoveContactFromStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        var membership = await _db.SegmentMemberships
            .FirstOrDefaultAsync(item => item.SegmentId == segmentId && item.ContactId == contactId, cancellationToken);

        if (membership is null)
        {
            return;
        }

        _db.SegmentMemberships.Remove(membership);
        await SaveChangesAsync(cancellationToken);
    }
}
