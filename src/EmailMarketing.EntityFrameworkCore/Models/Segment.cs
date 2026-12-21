namespace EmailMarketing.EntityFrameworkCore;

public sealed class Segment : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public SegmentKind Kind { get; set; }
    public List<SegmentRule> Rules { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
