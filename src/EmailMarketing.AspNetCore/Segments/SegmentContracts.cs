using EmailMarketing.Core;

namespace EmailMarketing.AspNetCore;

public sealed record CreateSegmentRequest(
    string Name,
    string? Description,
    SegmentKind Kind,
    List<SegmentRule>? Rules = null);

public sealed record UpdateSegmentRequest(
    string Name,
    string? Description,
    List<SegmentRule>? Rules = null);

public sealed record SegmentResponse(
    Guid Id,
    string Name,
    string? Description,
    SegmentKind Kind,
    IReadOnlyList<SegmentRule> Rules,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static SegmentResponse From(Segment segment) => new(
        segment.Id,
        segment.Name,
        segment.Description,
        segment.Kind,
        segment.Rules,
        segment.CreatedAt,
        segment.UpdatedAt);
}
