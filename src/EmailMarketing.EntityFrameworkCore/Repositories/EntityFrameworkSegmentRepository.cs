using EmailMarketing.Core;
using Microsoft.EntityFrameworkCore;

namespace EmailMarketing.EntityFrameworkCore;

public sealed class EntityFrameworkSegmentRepository
    : EntityFrameworkRepositoryBase<Segment>, ISegmentRepository
{
    public EntityFrameworkSegmentRepository(EmailMarketingDbContext db)
        : base(db)
    {
    }

    public Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public async Task<IReadOnlyList<Segment>> ListSegmentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await Items
            .AsNoTracking()
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
    }

    public Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default) =>
        AddAsync(segment, cancellationToken);

    public Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default) =>
        UpdateAsync(segment, cancellationToken);

    public async Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(
        Segment segment,
        CancellationToken cancellationToken = default)
    {
        if (segment.Kind == SegmentKind.Dynamic)
        {
            var contacts = await Db.Contacts.AsNoTracking().ToListAsync(cancellationToken);
            return contacts
                .Where(item => SegmentMatcher.Matches(item, segment.Rules))
                .OrderBy(item => item.Email, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var contactIds = await Db.SegmentMemberships
            .AsNoTracking()
            .Where(item => item.SegmentId == segment.Id)
            .Select(item => item.ContactId)
            .ToListAsync(cancellationToken);

        if (contactIds.Count == 0)
        {
            return [];
        }

        return await Db.Contacts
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
        var exists = await Db.SegmentMemberships
            .AnyAsync(item => item.SegmentId == segmentId && item.ContactId == contactId, cancellationToken);

        if (!exists)
        {
            Db.SegmentMemberships.Add(new SegmentMembership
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
        var membership = await Db.SegmentMemberships
            .FirstOrDefaultAsync(item => item.SegmentId == segmentId && item.ContactId == contactId, cancellationToken);

        if (membership is null)
        {
            return;
        }

        Db.SegmentMemberships.Remove(membership);
        await SaveChangesAsync(cancellationToken);
    }
}
