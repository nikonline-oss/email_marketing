namespace EmailMarketing.EntityFrameworkCore;

public sealed class MailingSegment
{
    public Guid SegmentId { get; set; }
    public bool Include { get; set; } = true;
}
