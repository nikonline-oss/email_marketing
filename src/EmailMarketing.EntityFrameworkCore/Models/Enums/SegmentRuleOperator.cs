using System.Text.Json.Serialization;

namespace EmailMarketing.EntityFrameworkCore;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SegmentRuleOperator
{
    Equals,
    NotEquals,
    Contains,
    StartsWith,
    EndsWith,
    Exists,
    NotExists
}
