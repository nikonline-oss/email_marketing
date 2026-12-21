namespace EmailMarketing.EntityFrameworkCore;

public sealed class SegmentRule
{
    public string Field { get; set; } = string.Empty;
    public SegmentRuleOperator Operator { get; set; }
    public string? Value { get; set; }
}
