namespace EmailMarketing.EntityFrameworkCore;

internal sealed class SegmentMembership
{
    public Guid SegmentId { get; set; }
    public Guid ContactId { get; set; }
}
