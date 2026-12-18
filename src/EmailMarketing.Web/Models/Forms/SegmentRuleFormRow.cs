using EmailMarketing.Core;

namespace EmailMarketing.Web.Models;

public sealed class SegmentRuleFormRow
{
    public string Field { get; set; } = string.Empty;
    public SegmentRuleOperator Operator { get; set; } = SegmentRuleOperator.Equals;
    public string? Value { get; set; }
}
