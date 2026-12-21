namespace EmailMarketing.Core;

public sealed class SegmentService
{
    private readonly ISegmentRepository _segments;
    private readonly IContactRepository _contacts;
    private readonly TimeProvider _timeProvider;

    public SegmentService(ISegmentRepository segments, IContactRepository contacts, TimeProvider timeProvider)
    {
        _segments = segments;
        _contacts = contacts;
        _timeProvider = timeProvider;
    }

    public async Task<Segment> CreateAsync(
        string name,
        string? description,
        SegmentKind kind,
        IReadOnlyList<SegmentRule>? rules,
        CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var segment = new Segment
        {
            Name = TextRules.RequireName(name, "Segment name"),
            Description = TextRules.Optional(description),
            Kind = kind,
            CreatedAt = now,
            UpdatedAt = now
        };

        segment.Rules = BuildRules(kind, rules);

        await _segments.AddSegmentAsync(segment, cancellationToken);
        return segment;
    }

    public Task<IReadOnlyList<Segment>> ListAsync(CancellationToken cancellationToken = default) =>
        _segments.ListSegmentsAsync(cancellationToken);

    public async Task<Segment> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _segments.GetSegmentAsync(id, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Segment '{id}' was not found.");
    }

    public async Task<Segment> UpdateAsync(
        Guid id,
        string name,
        string? description,
        IReadOnlyList<SegmentRule>? rules,
        CancellationToken cancellationToken = default)
    {
        var segment = await GetAsync(id, cancellationToken);
        segment.Name = TextRules.RequireName(name, "Segment name");
        segment.Description = TextRules.Optional(description);
        segment.Rules = BuildRules(segment.Kind, rules);
        segment.UpdatedAt = _timeProvider.GetUtcNow();

        await _segments.UpdateSegmentAsync(segment, cancellationToken);
        return segment;
    }

    public async Task AddContactAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        var segment = await GetAsync(segmentId, cancellationToken);
        if (segment.Kind != SegmentKind.Static)
        {
            throw EmailMarketingException.Validation(
                "Contacts can be added manually only to a static segment.");
        }

        _ = await _contacts.GetContactAsync(contactId, cancellationToken)
            ?? throw EmailMarketingException.NotFound($"Contact '{contactId}' was not found.");

        await _segments.AddContactToStaticSegmentAsync(segmentId, contactId, cancellationToken);
    }

    public async Task RemoveContactAsync(
        Guid segmentId,
        Guid contactId,
        CancellationToken cancellationToken = default)
    {
        var segment = await GetAsync(segmentId, cancellationToken);
        if (segment.Kind != SegmentKind.Static)
        {
            throw EmailMarketingException.Validation(
                "Contacts can be removed manually only from a static segment.");
        }

        await _segments.RemoveContactFromStaticSegmentAsync(segmentId, contactId, cancellationToken);
    }

    public async Task<IReadOnlyList<Contact>> GetMembersAsync(
        Guid segmentId,
        CancellationToken cancellationToken = default)
    {
        var segment = await GetAsync(segmentId, cancellationToken);
        return await _segments.ResolveSegmentContactsAsync(segment, cancellationToken);
    }

    private static List<SegmentRule> BuildRules(SegmentKind kind, IReadOnlyList<SegmentRule>? rules)
    {
        if (kind == SegmentKind.Static)
        {
            if (rules is { Count: > 0 })
            {
                throw EmailMarketingException.Validation(
                    "A static segment must not contain dynamic rules.");
            }

            return [];
        }

        var result = new List<SegmentRule>();
        if (rules is null)
        {
            return result;
        }

        foreach (var rule in rules)
        {
            SegmentMatcher.ValidateRule(rule);
            result.Add(new SegmentRule
            {
                Field = rule.Field.Trim(),
                Operator = rule.Operator,
                Value = rule.Value
            });
        }

        return result;
    }
}
