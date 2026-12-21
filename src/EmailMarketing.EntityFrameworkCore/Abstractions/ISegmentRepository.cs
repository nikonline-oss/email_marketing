namespace EmailMarketing.EntityFrameworkCore;

public interface ISegmentRepository
{
    Task<Segment?> GetSegmentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Segment>> ListSegmentsAsync(CancellationToken cancellationToken = default);

    Task AddSegmentAsync(Segment segment, CancellationToken cancellationToken = default);

    Task UpdateSegmentAsync(Segment segment, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Contact>> ResolveSegmentContactsAsync(
        Segment segment,
        CancellationToken cancellationToken = default);

    Task AddContactToStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default);

    Task RemoveContactFromStaticSegmentAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default);
}
